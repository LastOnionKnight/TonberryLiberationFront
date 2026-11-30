using Dalamud.Game.Command;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Glasswork;
using Glasswork.Dalamud;
using TonberryLiberationFront.Plugin.Windows;
using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace TonberryLiberationFront.Plugin;

public sealed class Plugin : IDalamudPlugin
{
    public string Name => "Tonberry Liberation Front";
    private const string TlfCommand = "/tlf";
    private const string ToggleCommand = "/khparty";
    private const string ConfigCommand = "/khpartycfg";
    private const string InfoCommand = "/khpbinfo";

    [PluginService] public static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] public static ICommandManager        CommandManager   { get; private set; } = null!;
    [PluginService] public static IPartyList             PartyList        { get; private set; } = null!;
    [PluginService] public static IClientState           ClientState      { get; private set; } = null!;
    [PluginService] public static IFramework             Framework        { get; private set; } = null!;
    [PluginService] public static ITextureProvider       Textures         { get; private set; } = null!;
    [PluginService] public static IPluginLog             Log              { get; private set; } = null!;
    [PluginService] public static IDataManager           Data             { get; private set; } = null!;
    [PluginService] public static IObjectTable           Objects          { get; private set; } = null!;
    [PluginService] public static ITargetManager         Targets          { get; private set; } = null!;
    [PluginService] public static IChatGui              Chat             { get; private set; } = null!;
    [PluginService] public static IGameGui               GameGui          { get; private set; } = null!;

    public static Configuration Config { get; private set; } = null!;
    public static GlassworkHost GlassworkHost { get; private set; } = null!;
    public static WindowManager WindowMgr { get; private set; } = null!;
    public static AssetLoader Assets { get; private set; } = null!;

    private static DateTime lastAddonCheck = DateTime.MinValue;
    private static short savedPartyListX = 0;
    private static short savedPartyListY = 0;
    private static bool isPartyListHidden = false;

    public Plugin(Dalamud.Plugin.IDalamudPluginInterface pluginInterface)
    {
        pluginInterface.Inject(this);
        
        Config = Configuration.Load();
        GlassworkHost = new GlassworkHost(PluginInterface, Log);
        GlassworkHost.Look = Look.Eorzea();
        GlassworkHost.FollowGameTheme = true;

        Assets = new AssetLoader(Textures, Log, PluginInterface.AssemblyLocation.DirectoryName!);
        WindowMgr = new WindowManager();

        PluginInterface.UiBuilder.Draw += WindowMgr.Draw;
        PluginInterface.UiBuilder.OpenConfigUi += OnOpenConfigUi;
        PluginInterface.UiBuilder.OpenMainUi += OnOpenMainUi;

        Framework.Update += OnFrameworkUpdate;

        CommandManager.AddHandler(TlfCommand, new CommandInfo(OnTlfCommand)
        {
            HelpMessage = "TLF options: /tlf (toggle), /tlf layout (edit mode), /tlf config (settings)"
        });

        // Deprecated aliases
        CommandManager.AddHandler(ToggleCommand, new CommandInfo(OnToggle)
        {
            HelpMessage = "(Deprecated) Toggle KH-style party bars on or off."
        });
        CommandManager.AddHandler(ConfigCommand, new CommandInfo(OnConfig)
        {
            HelpMessage = "(Deprecated) Open the KH Party Bars configuration window."
        });
        CommandManager.AddHandler(InfoCommand, new CommandInfo(OnInfo)
        {
            HelpMessage = "Print TLF version and diagnostics."
        });

        Log.Info($"[{Name}] loaded. Enabled={Config.Enabled}.");
    }

    private unsafe void OnFrameworkUpdate(IFramework framework)
    {
        UpdateVanillaPartyListVisibility();
    }

    public static unsafe void UpdateVanillaPartyListVisibility()
    {
        if (Config == null || GameGui == null) return;

        // Throttle to once every 500ms so we never lag the game
        if ((DateTime.UtcNow - lastAddonCheck).TotalMilliseconds < 500) return;
        lastAddonCheck = DateTime.UtcNow;

        bool shouldHide = Config.Enabled && Config.HideVanillaPartyList;
        var addonPtr = GameGui.GetAddonByName("_PartyList");
        var addon = (AtkUnitBase*)(nint)addonPtr;
        if (addon != null)
        {
            if (shouldHide)
            {
                if (addon->X != -9999)
                {
                    savedPartyListX = addon->X;
                    savedPartyListY = addon->Y;
                    addon->SetPosition(-9999, -9999);
                    isPartyListHidden = true;
                }
            }
            else if (isPartyListHidden)
            {
                addon->SetPosition(savedPartyListX, savedPartyListY);
                isPartyListHidden = false;
            }
        }
    }

    private void OnTlfCommand(string cmd, string args)
    {
        args = args.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(args))
        {
            Config.Enabled = !Config.Enabled;
            Config.Save();
            return;
        }

        if (args == "layout")
        {
            Config.EditMode = !Config.EditMode;
            Config.Save();
        }
        else if (args == "snap" || args == "bottom")
        {
            Config.Position = new Vector2(Config.PlayerBarPosition.X, Config.PlayerBarPosition.Y + (200f * Config.UiScale) + 8f);
            WindowManager.ForceReposition = 3;
            Config.Save();
            Chat.Print("[TLF] Party bars snapped directly below the player orb.");
        }
        else if (args == "config")
        {
            WindowMgr.Config.Toggle();
        }
    }

    private void OnToggle(string cmd, string args)
    {
        Config.Enabled = !Config.Enabled;
        Config.Save();
    }

    private void OnConfig(string cmd, string args)
    {
        WindowMgr.Config.Toggle();
    }

    private void OnInfo(string cmd, string args)
    {
        var ver = typeof(Plugin).Assembly.GetName().Version;
        var disp = ImGui.GetIO().DisplaySize;
        var sb = new System.Text.StringBuilder();
        void Line(string s) { Chat.Print(s); sb.AppendLine(s); }

        Line($"[{Name}] v{ver}");
        Line($"DisplaySize: {disp.X:0} x {disp.Y:0}");
        Line($"Enabled={Config.Enabled}  EditMode={Config.EditMode}");
        Line($"Party: {PartyList.Length} member(s)");
        var me = Objects.LocalPlayer;
        if (me is not null)
        {
            var e = KhRosterEntry.FromLocalPlayer(me, false);
            Line($"Player: {e.Name}  {e.JobAbbr}  Lv{e.Level}");
        }
        else
        {
            Line("Player: (not available)");
        }
        Line($"Party bar: ({Config.Position.X:0}, {Config.Position.Y:0})  Lock={Config.LockPosition}");
        Line($"Player bar: ({Config.PlayerBarPosition.X:0}, {Config.PlayerBarPosition.Y:0})  Lock={Config.LockPlayerBar}");

        TonberryLiberationFront.Plugin.Windows.WindowManager.PendingClipboard = sb.ToString();
        Chat.Print("(copied to clipboard)");
    }

    private void OnOpenConfigUi() => WindowMgr.Config.Toggle();
    private void OnOpenMainUi() => Config.Enabled = !Config.Enabled;

    public unsafe void Dispose()
    {
        Framework.Update -= OnFrameworkUpdate;

        // Restore vanilla party list upon unloading
        try
        {
            if (isPartyListHidden)
            {
                var addonPtr = GameGui.GetAddonByName("_PartyList");
                var addon = (AtkUnitBase*)(nint)addonPtr;
                if (addon != null)
                {
                    addon->SetPosition(savedPartyListX, savedPartyListY);
                }
            }
        }
        catch
        {
        }

        PluginInterface.UiBuilder.Draw -= WindowMgr.Draw;
        PluginInterface.UiBuilder.OpenConfigUi -= OnOpenConfigUi;
        PluginInterface.UiBuilder.OpenMainUi -= OnOpenMainUi;
        CommandManager.RemoveHandler(TlfCommand);
        CommandManager.RemoveHandler(ToggleCommand);
        CommandManager.RemoveHandler(ConfigCommand);
        CommandManager.RemoveHandler(InfoCommand);
        WindowMgr.Dispose();
        GlassworkHost.Dispose();
        Assets.Dispose();
    }
}

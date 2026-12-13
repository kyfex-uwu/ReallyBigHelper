using System;
using Celeste.Mod.Entities;
using Celeste.Mod.Meta;
using Microsoft.Xna.Framework;
using MonoMod.Cil;
using MonoMod.Utils;

namespace Celeste.Mod.ReallyBigHelper;

[CustomEntity("ReallyBigHelper/SetEndScreenTrigger")]
public class SetEndscreenTrigger : Trigger {
    public readonly string name;
    public readonly bool onEnter;
    public SetEndscreenTrigger(EntityData data, Vector2 offset) : base(data, offset) {
        this.onEnter = data.Bool("onEnter", true);
        this.name = data.Bool("clear") ? null : data.String("name");
    }
    public static readonly string customEndscreenName = "ReallyBigHelper_customEndscreenName";
    
    private static void setCustomEndScreen(Level level, string name) {
        ReallyBigHelperModule.Session.currentEndscreen = name;
    }
    
    public override void OnEnter(Player player) {
        base.OnEnter(player);
        if(this.onEnter) setCustomEndScreen(this.SceneAs<Level>(), this.name);
    }
    public override void OnLeave(Player player) {
        base.OnLeave(player);
        if(!this.onEnter) setCustomEndScreen(this.SceneAs<Level>(), this.name);
    }
    
    public static void Load() {
        IL.Celeste.LevelExit.playCustomCompleteScreenMusic += customMusic;
        On.Celeste.LevelExit.LoadCompleteThread += customMetaInject;
    }
    public static void Unload() {
        IL.Celeste.LevelExit.playCustomCompleteScreenMusic -= customMusic;
        On.Celeste.LevelExit.LoadCompleteThread -= customMetaInject;
    }

    private static void customMusic(ILContext ctx) {
        var cursor = new ILCursor(ctx);

        cursor.GotoNext(MoveType.After, instr => instr.MatchStloc0());
        cursor.EmitLdloc0();
        cursor.EmitLdarg0();
        cursor.EmitDelegate(getCustomMusicMaybe);
        cursor.EmitStloc0();
    }

    private static MapMetaCompleteScreen getCompleteScreen(LevelExit self) {
        var customEndScreen = ReallyBigHelperModule.Session.currentEndscreen;
        if (!ReallyBigHelperModule.chapterData.TryGetValue(self.session.Area.SID, out var meta) ||
            (int) self.session.Area.Mode >= meta.Length || customEndScreen == null) return null;

        return meta[(int)self.session.Area.Mode].GetCompleteScreen(customEndScreen);
    }

    private static string[] getCustomMusicMaybe(string[] orig, LevelExit self) {
        var completeScreen = getCompleteScreen(self);
        if (completeScreen == null) return orig;
        
        return completeScreen.MusicBySide ?? orig;
    }

    private static void customMetaInject(On.Celeste.LevelExit.orig_LoadCompleteThread orig, LevelExit self)
    {
        if(ReallyBigHelperModule.Session.currentEndscreen == null) {
            orig(self);
            return;
        }

        AreaData area = AreaData.Get(self.session);
        MapMetaCompleteScreen old = area.Meta.CompleteScreen;
        area.Meta.CompleteScreen = getCompleteScreen(self);
        orig(self);
        area.Meta.CompleteScreen = old;
    }
}
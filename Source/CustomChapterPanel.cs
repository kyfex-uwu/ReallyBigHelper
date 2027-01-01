using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Celeste.Mod.Meta;
using Microsoft.Xna.Framework;
using Mono.Cecil.Cil;
using Monocle;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using MonoMod.Utils;

namespace Celeste.Mod.ReallyBigHelper;

public class CustomChapterPanel {

    private static readonly List<IDisposable> Hooks = [];
    
    private static MapMetaMountain currentMountain = null;

    public static void Load() {
        On.Celeste.OuiChapterPanel.SwapRoutine += SwapMixin;
        IL.Celeste.OuiChapterPanel.Reset += ResetMixin;
        IL.Celeste.OuiChapterPanel.Option.Render += OptionColorMixin;
        IL.Celeste.OuiChapterPanel.Render += RenderMixin;
        IL.Celeste.Maddy3D.SetRunAnim += TextureMixin;
        IL.Celeste.StrawberriesCounter.Render += StrawberryTexMixin;

        Hooks.Add(new ILHook(
            typeof(OuiChapterPanel).GetMethod("orig_Update", BindingFlags.Public | BindingFlags.Instance),
            UpdateMixin));
        Hooks.Add(new ILHook(
            typeof(OuiChapterPanel).GetMethod("orig_DrawCheckpoint", BindingFlags.NonPublic | BindingFlags.Instance),
            DrawCheckpointMixin));
        Hooks.Add(new ILHook(
            typeof(OuiChapterPanel).GetMethod("IncrementStats", BindingFlags.Public | BindingFlags.Instance).GetStateMachineTarget(),
            IncrementStatsMixin
        ));
    }
    public static void Unload() {
        On.Celeste.OuiChapterPanel.SwapRoutine -= SwapMixin;
        IL.Celeste.OuiChapterPanel.Reset -= ResetMixin;
        IL.Celeste.OuiChapterPanel.Option.Render -= OptionColorMixin;
        IL.Celeste.OuiChapterPanel.Render -= RenderMixin;
        IL.Celeste.Maddy3D.SetRunAnim -= TextureMixin;
        IL.Celeste.StrawberriesCounter.Render -= StrawberryTexMixin;

        foreach(var hook in Hooks) hook.Dispose();
    }

    private static bool IsCustom(OuiChapterPanel self) {
	    return ReallyBigHelperModule.chapterData.ContainsKey(self.Data.SID);
    }
    private static bool IsCustom(OuiChapterPanel.Option self, out CheckpointMetadata.RBHPos pos) {
	    pos = CheckpointMetadata.RBHPos.GetRBHPos(self);
	    return pos != null;
    }

    /**
     * current and next are the selected options
     */
    private static Coroutine SwapOption(OuiChapterPanel self, OuiChapterPanel.Option previous, OuiChapterPanel.Option next, bool vertical) {
	    return SwapOption(self, previous, CheckpointMetadata.RBHPos.GetRBHPos(next), vertical);
    }
    /**
     * current and next are the selected options
     */
    private static Coroutine SwapOption(OuiChapterPanel self, OuiChapterPanel.Option previous, CheckpointMetadata.RBHPos nextPos, bool vertical) {
	    return SwapOption(self, CheckpointMetadata.RBHPos.GetRBHPos(previous), nextPos, vertical);
    }

    /**
     * current and next are the selected options
     */
    private class SwapCoroutine : Coroutine {
	    public SwapCoroutine(IEnumerator insides) : base(insides) { }
    }

    private static bool _verticalSwapping = false;
    private static CheckpointMetadata.RBHPos _overrideRender = null;
    private static Coroutine SwapOption(OuiChapterPanel self, CheckpointMetadata.RBHPos prevPos, CheckpointMetadata.RBHPos nextPos, 
	    bool vertical, bool instant=false) {
	    foreach (SwapCoroutine coroutine in self.Components.components.FindAll(component => component is SwapCoroutine)) {
		    coroutine.RemoveSelf();
	    }

	    _overrideRender = prevPos;
	    var toReturn = new SwapCoroutine(SwapOptionInternal(self, prevPos, nextPos, vertical, instant));
	    if (instant) toReturn.Current.MoveNext();
	    return toReturn;
    }
    private static IEnumerator SwapOptionInternal(OuiChapterPanel self, CheckpointMetadata.RBHPos prevPos, CheckpointMetadata.RBHPos nextPos, 
	    bool vertical, bool instant=false) {
	    _verticalSwapping = vertical;
	    
	    int toHeight = nextPos.Height;
	    float fromHeight = self.height;
	    self.resizing = true;
	    if(fromHeight != toHeight) self.PlayExpandSfx(fromHeight, toHeight);
	    float offset = 800f;
	    float p;
	    for (p = 0.0f; p < 1.0; p = instant ? 1 : p + Engine.DeltaTime * 4f) {//goes halfway
		    if(!instant) yield return null;
		    self.contentOffset.X = (float) (440.0 + offset * (double) Ease.CubeIn(p));
		    self.height = MathHelper.Lerp(fromHeight, toHeight, Ease.CubeOut(p * 0.5f));
	    }

	    _overrideRender = null;
	    if (vertical) {
		    self.checkpoints.Clear();
		    foreach (var checkpoint in nextPos.parent.GetDisplayedChapters(self.Data.ToKey()))
			    self.checkpoints.Add(checkpoint.CreateOption(self.Data.ToKey()));

		    for (int index = 0; index < self.options.Count; ++index)
			    self.options[index].SlideTowards(index, self.options.Count, true);
	    }
	    self.option = self.options.FindIndex(option => IsCustom(option, out var pos) && pos == nextPos);
	    if (self.option == -1) self.option = 0;
	    
	    self.options[self.option].Pop = 1f;
	    for (p = 0.0f; p < 1.0; p = instant ? 1 : p + Engine.DeltaTime * 4f) {//goes the rest of the way
		    if(!instant) yield return null;
		    self.height = MathHelper.Lerp(fromHeight, toHeight, Ease.CubeOut(Math.Min(1f, (float) (0.5 + p * 0.5))));
		    self.contentOffset.X = (float) (440.0 + offset * (1.0 - Ease.CubeOut(p)));
	    }
	    self.contentOffset.X = 440f;
	    self.height = toHeight;
	    self.Focused = true;
	    self.resizing = false;
	    _verticalSwapping = false;
    }

    private static void IncrementStatsMixin(ILContext il)
    {
        ILCursor c = new ILCursor(il);
        c.GotoNext(MoveType.After, i => i.MatchLdfld<AreaModeStats>("Completed"));
        c.Emit(OpCodes.Ldarg_0);
        c.Emit(OpCodes.Ldfld, typeof(OuiChapterPanel).GetNestedTypes(BindingFlags.NonPublic).First(t => t.Name.StartsWith("<IncrementStats>")).GetField("<>4__this"));
        c.EmitDelegate(ForceStatsIncrement);
    }
    
    private static bool ForceStatsIncrement(bool complete, OuiChapterPanel self)
    {
        return complete || IsCustom(self); // If we don't do this the stats will show but not increment
    }

    private static IEnumerator SwapMixin(On.Celeste.OuiChapterPanel.orig_SwapRoutine orig, OuiChapterPanel self) {
        if (!IsCustom(self)) {
            yield return new SwapImmediately(orig(self));
            // return new SwapImmediately(SwapOption(self, self, true));
        }
    }
    
    private static void UpdateMixin(ILContext ctx) {
        var cursor = new ILCursor(ctx);

        cursor.GotoNext(MoveType.After, instr =>
	        instr.MatchCall<Entity>("Update"));
        cursor.EmitLdarg0();
        cursor.EmitDelegate(UpdateMountain);
        
        cursor.GotoNext(MoveType.After, instr =>
	        instr.MatchLdsfld("Celeste.Input", "MenuLeft"));
        ILLabel leftFinish = null;
        cursor.GotoNext(MoveType.After, instr => instr.MatchBrfalse(out leftFinish));
        
        cursor.GotoNext(MoveType.After, instr =>
            instr.MatchLdstr("event:/ui/world_map/chapter/tab_roll_left"));
        cursor.GotoNext(MoveType.After, 
	        instr => instr.MatchCallvirt<Wiggler>("Start"));
        cursor.EmitLdarg0();
        cursor.EmitDelegate(OnLeft);
        cursor.EmitBrtrue(leftFinish);
        
        cursor.GotoNext(MoveType.After, instr =>
	        instr.MatchLdsfld("Celeste.Input", "MenuRight"));
        ILLabel rightFinish = null;
        cursor.GotoNext(MoveType.After, instr => instr.MatchBrfalse(out rightFinish));
        
        cursor.GotoNext(MoveType.After, instr =>
            instr.MatchLdstr("event:/ui/world_map/chapter/tab_roll_right"));
        cursor.GotoNext(MoveType.After, 
	        instr => instr.MatchCallvirt<Wiggler>("Start"));
        cursor.EmitLdarg0();
        cursor.EmitDelegate(OnRight);
        cursor.EmitBrtrue(rightFinish);
        
        cursor.GotoNext(MoveType.After, instr =>
	       instr.MatchLdsfld("Celeste.Input", "MenuConfirm"));
        cursor.GotoNext(MoveType.Before, instr => instr.MatchBrfalse(out _));
        cursor.EmitLdarg0();
        cursor.EmitDelegate(OnConfirm);
        
        cursor.GotoNext(MoveType.After, instr =>
			instr.MatchLdsfld("Celeste.Input", "MenuCancel"));
        cursor.GotoNext(MoveType.Before, instr => instr.MatchBrfalse(out _));
        cursor.EmitLdarg0();
        cursor.EmitDelegate(OnCancel);
    }

    private static bool OnLeft(OuiChapterPanel self) {
	    return OnSide(self, true);
    }
    private static bool OnRight(OuiChapterPanel self) {
	    return OnSide(self, false);
    }

    private static bool OnSide(OuiChapterPanel self, bool left) {
	    if(IsCustom(self)) {
		    self.Add(SwapOption(self, self.options[self.option + (left ? 1 : -1)], 
			    self.options[self.option], false));
		    return true;
	    }

	    return false;
    }

    private static bool OnConfirm(bool normalExecution, OuiChapterPanel self) {
	    if (!normalExecution || !IsCustom(self)) return normalExecution;
	    
	    var final = CheckpointMetadata.RBHPos.GetRBHPos(self.options[self.option]);
	    if (final == null) return false;
	    
	    if (final.Id != -1) {
		    self.Start(final.StartLevel(self.Data.ToKey()));
	    }else if(final.Chapters.Count>0){
		    self.Add(SwapOption(self, self.options[self.option],
			    final.Chapters[0], true));
	    }
	    return false;
    }
    private static bool OnCancel(bool normalExecution, OuiChapterPanel self) {
	    if (!normalExecution || !IsCustom(self)) return normalExecution;
	    
	    var final = CheckpointMetadata.RBHPos.GetRBHPos(self.options[self.option]);
	    if (final == null) return false;
	    
	    if (final.parent.parent == null) {
		    self.Overworld.Goto<OuiChapterSelect>();
	    }else{
		    self.Add(SwapOption(self, self.options[self.option],
			    final.parent, true));
	    }
	    return false;
    }
    
    private static void ResetMixin(ILContext ctx) {
	    var cursor = new ILCursor(ctx);

	    //IL_00bf: stfld        float32 Celeste.OuiChapterPanel::height
	    cursor.GotoNext(MoveType.After,
		    instr => instr.MatchStfld<OuiChapterPanel>("height"));
	    cursor.EmitLdarg0();
	    cursor.EmitDelegate(InitPanel);
	    var jumpBack = cursor.Next;
	    
	    // IL_024a: ldarg.0      // this
	    // IL_024b: ldc.i4.1
	    // IL_024c: stfld        bool Celeste.OuiChapterPanel::selectingMode
	    cursor.GotoNext(MoveType.After, instr => instr.MatchStfld<OuiChapterPanel>("selectingMode"));
	    var endLabel = cursor.MarkLabel();
	    
	    cursor.Goto(jumpBack, MoveType.Before);
	    cursor.EmitBrtrue(endLabel);
    }

    private static bool InitPanel(OuiChapterPanel self) {
	    if (!IsCustom(self)) return false;
	    // var pos = CheckpointMetadata.RBHPos.GetRBHPos(self.options[self.option]);

		self.checkpoints.Clear();
		self.selectingMode = false;
		if (ReallyBigHelperModule.chapterData.TryGetValue(self.Data.SID, out var meta)) {
			var visible = meta.Cleaned.Chapters.Find(chapter => chapter.shouldShow(self.Data.ToKey()));
			SwapOption(self, visible, visible, true, true);
		}


		return true;
    }

    private static void OptionColorMixin(ILContext ctx) {
	    var cursor = new ILCursor(ctx);
	    
	    // IL_00d9: call         valuetype [FNA]Microsoft.Xna.Framework.Color [FNA]Microsoft.Xna.Framework.Color::get_White()
	    cursor.GotoNext(MoveType.After, instr => instr.MatchCall<Color>("get_White"));
	    cursor.EmitLdarg0();
	    cursor.EmitDelegate(CustomColor);
    }

    private static Color CustomColor(Color orig, OuiChapterPanel.Option self) {
	    if (!IsCustom(self, out var pos)) return orig;
	    return pos.IconColor;
    }
    
    // private static void blockMaddyReset(ILContext il)
    // {
    //     ILCursor c = new ILCursor(il);
    //     c.GotoNext(MoveType.Before, i => i.MatchStloc0());
    //     c.Emit(OpCodes.Ldarg_0);
    //     c.EmitDelegate(tryBlockMaddy);
    // }
    //
    // private static Vector3 tryBlockMaddy(Vector3 orig, Overworld self)
    // {
    //     if(self.lastArea >= 0 && self.lastArea < AreaData.Areas.Count) {
    //         if(ReallyBigHelperModule.chapterData.TryGetValue(AreaData.Areas[self.lastArea].SID, out var meta) && meta.Length > 0) {
    //             return Vector3.Zero;
    //         }
    //     }
    //     return orig;
    // }
    
    private static bool[] GetBerryList(OuiChapterPanel self, CheckpointMetadata.RBHPos position, out int trueBerryCount) {
        var mode = (int) self.Area.Mode;
        var subchapterIds = position.allIds().ToList().FindAll(id => id>=0);
    
        ReallyBigHelperModule.SaveData.getAreaData(self.Area.SID);
        trueBerryCount = ReallyBigHelperModule.SaveData.getAreaData(self.Area.SID)
            .getSpecialCount(position.allIds().ToList());
    
        var length = 0;
        for (int i = 0; i < subchapterIds.Count; i++) {
            length += subchapterIds[i] != 0
                ? self.Data.Mode[mode].Checkpoints[subchapterIds[i] - 1].Strawberries
                : self.Data.Mode[mode].StartStrawberries;
        }
    
        var berryList = new bool[length];
        int index = 0;
        for(int i=0;i<subchapterIds.Count;i++) {
            length=subchapterIds[i] != 0
                ? self.Data.Mode[mode].Checkpoints[subchapterIds[i] - 1].Strawberries
                : self.Data.Mode[mode].StartStrawberries;
    
            for (int i2 = 0; i2 < length;i2++) {
                EntityData entityData = self.Data.Mode[mode].StrawberriesByCheckpoint[subchapterIds[i], i2]; // Changed from 0 to make the polaroid berries work correctly
                foreach (EntityID strawberry in self.RealStats.Modes[mode].Strawberries) {
                    if (entityData != null && entityData.Level.Name == strawberry.Level &&
                        entityData.ID == strawberry.ID) {
                        trueBerryCount++;
                        berryList[index] = true;
                        break;
                    }
                }
    
                index++;
            }
        }
    
        return berryList;
    }
    
    private static void DrawCheckpointMixin(ILContext ctx) {
        var cursor = new ILCursor(ctx);
        // IL_000d: callvirt     instance class Monocle.MTexture Celeste.OuiChapterPanel::GetCheckpointPreview(valuetype Celeste.AreaKey, string)
        cursor.GotoNext(MoveType.After, instr =>
            instr.MatchCallvirt<OuiChapterPanel>("GetCheckpointPreview"));
        cursor.EmitLdarg2();
        cursor.EmitLdarg0();
        cursor.EmitDelegate(PolaroidCustomPolaroid);
        
        // IL_012e: ldfld        bool Celeste.SaveData::DebugMode
        cursor.GotoNext(MoveType.After, instr => instr.MatchLdfld<SaveData>("DebugMode"));
        cursor.EmitLdarg0();
        cursor.EmitDelegate(ShowChapterAnyways);//todo: short circuit this sooner
        
        // IL_0240: ldloc.1      // checkpointRotation
        // IL_0241: ldc.r4       1
        // IL_0246: call         valuetype [FNA]Microsoft.Xna.Framework.Vector2 Monocle.Calc::AngleToVector(float32, float32)
        cursor.GotoNext(MoveType.After,
            instr => instr.MatchLdloc1(),
            instr => instr.MatchLdcR4(1),
            instr => instr.MatchCall("Monocle.Calc", "AngleToVector"));
        cursor.EmitLdarg2();
        cursor.EmitLdarg0();
        cursor.EmitLdloca(7);
        cursor.EmitLdloca(8);
        cursor.EmitDelegate(PolaroidReplaceBerries);
        
        // IL_0292: ldfld        int32 Celeste.AreaData::CassetteCheckpointIndex
        // IL_0297: ldarg.3      // checkpointIndex
        // IL_0298: bne.un.s     IL_0300
        // cursor.GotoNext(MoveType.After,
        //     instr => instr.MatchLdfld<AreaData>("CassetteCheckpointIndex"),
        //     instr => instr.MatchLdarg3(),
        //     instr => instr.MatchBneUn(out _));
        // cursor.GotoPrev(MoveType.Before, instr => instr.MatchBneUn(out _));
        // cursor.EmitPop();
        // cursor.EmitPop();
        // cursor.EmitLdcI4(0);
        // cursor.EmitLdcI4(1); //todo: handle cassette appropriately
    }
    
    private static MTexture PolaroidCustomPolaroid(MTexture orig, OuiChapterPanel.Option option, OuiChapterPanel self) {
	    if (!IsCustom(option, out var position)) return orig;
        return MTN.Checkpoints[Path.Join(self.Area.SID, position.DialogKey).Replace('\\', '/')];
    }

    private static bool ShowChapterAnyways(bool orig, OuiChapterPanel self) {
	    if (IsCustom(self)) return false;
	    return orig;
    }
    
    private static void PolaroidReplaceBerries(OuiChapterPanel.Option option, OuiChapterPanel self,
        ref int length, ref bool[] strawberryArray) {
	    if (!IsCustom(option, out var position)) return;
        strawberryArray = GetBerryList(self, position, out _);
        length = strawberryArray.Length;
    }

    private static void UpdateMountain(OuiChapterPanel self) {
	    if (!IsCustom(self.options[self.option], out var position)) {
		    currentMountain = null;
		    return;
	    }
        
        var mountainData = position.GetMountain();
        if (mountainData != null && self.Overworld.Current == self) {
            self.Overworld.Mountain.EaseCamera(self.Area.ID,
                self.EnteringChapter ? mountainData.Zoom.Convert() : mountainData.Select.Convert(),
                null, true);
            self.Overworld.Mountain.Model.EaseState(mountainData.State);

            if (mountainData != currentMountain) {
                self.Overworld.Maddy.Hide();
                currentMountain = mountainData;
            }else if(self.Overworld.Maddy.alpha == 0) {
                self.Overworld.Maddy.Position = new Vector3(
                    mountainData.Cursor.Length >= 1 ? mountainData.Cursor[0] : 0, 
                    mountainData.Cursor.Length >= 2 ? mountainData.Cursor[1] : 0, 
                    mountainData.Cursor.Length >= 3 ? mountainData.Cursor[2] : 0);
                self.Overworld.Maddy.Running();
            }
        }else {
            currentMountain = null;
            // self.Overworld.Maddy.Hide();
        }
    }
    
    private static void TextureMixin(ILContext ctx) {
        var cursor = new ILCursor(ctx);
    
        cursor.GotoNext(MoveType.Before, instr => instr.MatchStloc0());
        cursor.EmitDelegate(CustomMarkerTexture);
    }
    
    private static string CustomMarkerTexture(string dfault) {
        return currentMountain?.MarkerTexture ?? dfault;
    }
    
    private static void RenderMixin(ILContext ctx) {
        var cursor = new ILCursor(ctx);
        var first = cursor.Next;
        
        
        // IL_0031: callvirt     instance !0/*class Celeste.OuiChapterPanel/Option*/ class [System.Collections]System.Collections.Generic.List`1<class Celeste.OuiChapterPanel/Option>::get_Item(int32)
        // IL_0036: ldloc.0      // optionsRenderPosition
        while (cursor.TryGotoNext(MoveType.After,
	               instr => instr.MatchCallvirt<List<OuiChapterPanel.Option>>("get_Item"),
	               instr => instr.MatchLdloc0())) {
	        cursor.EmitLdarg0();
	        cursor.EmitDelegate(ReplaceOptionPos);
        }
        cursor.Goto(first);
        
        cursor.GotoNext(MoveType.Before,
            instr => instr.MatchStloc(2));
        cursor.Emit(OpCodes.Ldarg_0);
        cursor.Emit(OpCodes.Ldc_I4_1);
        cursor.EmitDelegate(ReskinCard);
    
        cursor.GotoNext(MoveType.Before,
            instr => instr.MatchStloc(3));
        cursor.Emit(OpCodes.Ldarg_0);
        cursor.Emit(OpCodes.Ldc_I4_0);
        cursor.EmitDelegate(ReskinCard);
        
        // IL_024a: callvirt     instance !0/*class Celeste.OuiChapterPanel/Option*/ class [System.Collections]System.Collections.Generic.List`1<class Celeste.OuiChapterPanel/Option>::get_Item(int32)
        // IL_024f: ldfld        string Celeste.OuiChapterPanel/Option::Label
        cursor.GotoNext(MoveType.Before,
	        instr => instr.MatchCallvirt<List<OuiChapterPanel.Option>>("get_Item"),
	        instr => instr.MatchLdfld<OuiChapterPanel.Option>("Label"));
        cursor.Goto(cursor.Next, MoveType.After);
        cursor.EmitLdarg0();
        cursor.EmitDelegate(SwapLabelOption);
        
        cursor.GotoNext(MoveType.After, instr =>
            instr.MatchLdfld<OuiChapterPanel>("selectingMode"));
        cursor.GotoNext(MoveType.Before, instr =>
            instr.MatchBrfalse(out _));
        cursor.EmitLdarg0();
        cursor.EmitDelegate(CustomRender);
        
        cursor.GotoNext(MoveType.After, instr =>
            instr.MatchLdfld<OuiChapterPanel>("selectingMode"));
        cursor.EmitLdarg0();
        cursor.EmitDelegate(ShouldntDrawCheckpoints);
    }
    private static bool ShouldntDrawCheckpoints(bool orig, OuiChapterPanel self) {
        return orig || IsCustom(self);
    }

    private static Vector2 ReplaceOptionPos(Vector2 orig, OuiChapterPanel self) {
	    if (!_verticalSwapping && IsCustom(self)) return new Vector2(self.Position.X + 440, orig.Y);
		return orig;
    }

    private static OuiChapterPanel.Option SwapLabelOption(OuiChapterPanel.Option orig, OuiChapterPanel self) {
	    if (_overrideRender != null && IsCustom(self)) return _overrideRender.StaleOption ?? orig;
	    return orig;
    }
    
    private static Sprite _customHeartSprite;
    private static string _customHeartSpritePath;
    
    private static bool ShouldShowHeart(CheckpointMetadata.RBHPos position, AreaKey area) {
	    switch (position.ShowHeartWhen) {
		    case "default":
			    if(position.MHH_HeartID != null) {
				    return ReallyBigHelperModule.hasMultiHeartCached &&
				           MHHFeatures.heartIsCollected(AreaData.Get(area), position.MHH_HeartID);
			    }
    
			    return SaveData.Instance.GetAreaStatsFor(area).Modes[(int)area.Mode].HeartGem;
		    case "moonberry":
			    return ReallyBigHelperModule.SaveData.getAreaData(area.SID)
				    .hasBerry(ReallyBigHelperSaveData.SpecialBerryType.MOONBERRY,
					    position.allIds().ToList().FindAll(id => id >= 0));
		    case "all children": 
			    foreach(var child in position.Chapters)
				    if (!ShouldShowHeart(child, area))
					    return false;
			    return true;
		    case "any children": 
			    foreach(var child in position.Chapters)
				    if (ShouldShowHeart(child, area))
					    return true;
			    return false;
	    }
    
	    return false;
    }
    
    private static bool CustomRender(bool orig, OuiChapterPanel self) {
	    if (!IsCustom(self.options[self.option], out var position)) return orig;
	    position = _overrideRender ?? position;
	    
        switch (position.DisplayType) {
            case CheckpointMetadata.DisplayTypes.INFO:
	            self.strawberries.Visible = true;
	            self.deaths.Visible = true;
	            self.heart.Visible = true;
        
                if (ShouldShowHeart(position, self.Area)) {
                    self.strawberriesOffset = new Vector2(120f, -40f);
                    self.deathsOffset = new Vector2(120f, 40.0f);
                    if (position.HeartTexture != null) {
	                    if(_customHeartSpritePath != position.HeartTexture) {
		                    if(_customHeartSprite != null) self.Remove(_customHeartSprite);
		                    _customHeartSprite = GFX.GuiSpriteBank.Create(position.HeartTexture);
		                    self.Add(_customHeartSprite);
		                    _customHeartSpritePath = position.HeartTexture;
		                    _customHeartSprite.Play("spin");
	                    }
	                    self.heart.Visible = false;
                    }
                    
                }else {
                    self.strawberriesOffset = new Vector2(0f, -40f);
                    self.deathsOffset = new Vector2(0f, 40.0f);
                    self.heart.Visible = false;
                    self.Remove(_customHeartSprite);
                    _customHeartSprite = null;
                    _customHeartSpritePath = null;
                }
                var rootPos = self.contentOffset + new Vector2(0.0f, 170f);
                self.strawberries.Position = rootPos + self.strawberriesOffset;
                self.deaths.Position = rootPos + self.deathsOffset;
                self.heart.Position = rootPos + self.heartOffset;
	            if (_customHeartSprite != null)
		            _customHeartSprite.Position = self.heart.Position;
                
                var berries = GetBerryList(self, position, out int berryCount);
                self.strawberries.Amount = berryCount;
                self.strawberries.OutOf = berries.Length;
                self.deaths.icon = position.DeathIcon;
                
                if(position.parent.parent != null || self.DisplayedStats == self.RealStats) { // If it's null this is the top checkpoint icon which should have death increment
                    self.deaths.Amount = ReallyBigHelperModule.SaveData.getAreaData(self.Area.SID)
                        .getDeaths(position.allIds().ToList().FindAll(id => id>=0));
                    self.deaths.flashTimer = 0;
                }
                self.Components.Render();
        
                break;
            case CheckpointMetadata.DisplayTypes.PREVIEW:
	            self.strawberries.Visible = false;
	            self.deaths.Visible = false;
	            self.heart.Visible = false;
                self.DrawCheckpoint(self.Position + new Vector2(self.contentOffset.X,340), 
	                _overrideRender?.StaleOption ?? self.options[self.option], self.option);
                break;
            case CheckpointMetadata.DisplayTypes.NONE: 
	            self.strawberries.Visible = false;
	            self.deaths.Visible = false;
	            self.heart.Visible = false;
                break;
        }
    
        return false;
    }

    private static void StrawberryTexMixin(ILContext ctx) {
	    var cursor = new ILCursor(ctx);
	    
	    //stloc.s      id
	    cursor.GotoNext(MoveType.After, instr => instr.MatchStloc(8));
	    cursor.EmitLdloc(8);
	    cursor.EmitLdarg0();
	    cursor.EmitDelegate(CustomStrawberry);
	    cursor.EmitStloc(8);
    }

    private static string CustomStrawberry(string orig, StrawberriesCounter self) {
	    if (!(self.Entity is OuiChapterPanel)) return orig;
	    var panel = self.Entity as OuiChapterPanel;

	    if (IsCustom(panel.options[panel.option], out var pos)) {
		    return pos.StrawberryIcon;
	    }

	    return orig;
    }
    
    private static MTexture ReskinCard(MTexture orig, OuiChapterPanel self, bool top) {
	    if (!IsCustom(self)) return orig;
    
	    var position = _overrideRender ?? CheckpointMetadata.RBHPos.GetRBHPos(self.options[self.option]);
    
	    if(position != null) {
		    var allBerryData = ReallyBigHelperModule.SaveData.getAreaData(self.Data.SID).specialBerryData;
		    foreach (PanelStyle style in position.PanelColor) {
			    foreach (var specialBerry in position.specialBerries) {
				    if(specialBerry.GetBerryType() == style.GetBerry() && 
				       allBerryData.TryGetValue(specialBerry.CollectedCheckpoint, out var theseBerries) &&
				       theseBerries.Contains(specialBerry.GetBerryType()))
					    return GFX.Gui[top ? style.TopTexture : style.Texture];
			    }
		    }
	    }
	    return GFX.Gui[top ? "areaselect/cardtop" : "areaselect/card"];
    }
}
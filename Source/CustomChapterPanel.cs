using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Build.Utilities;
using Microsoft.Xna.Framework;
using Mono.Cecil.Cil;
using Monocle;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using MonoMod.Utils;
using On.FMOD;

namespace Celeste.Mod.ReallyBigHelper;

public class CustomChapterPanel {
    // public static readonly Dictionary<OuiChapterPanel, CheckpointMetadata.Final> positions = new();
    // public static readonly HashSet<OuiChapterPanel> storedFakeSwap = new();
    // public static readonly HashSet<CheckpointMetadata.Final> optionsCorrect = [];

    private static List<ILHook> hooks = new();

    // private static MethodInfo getStrawberryWidth = typeof(OuiChapterPanel).GetMethod("getStrawberryWidth",
    //     BindingFlags.NonPublic | BindingFlags.Instance);
    // private static MethodInfo correctInitialStrawberryOffset = typeof(OuiChapterPanel).GetMethod("correctInitialStrawberryOffset",
    //     BindingFlags.NonPublic | BindingFlags.Static);
    
    // private static MapMetaMountain currentMountain = null;

    public static void Load() {
        On.Celeste.OuiChapterPanel.SwapRoutine += swapMixin;
        IL.Celeste.OuiChapterPanel.Reset += resetMixin;
        IL.Celeste.OuiChapterPanel.Option.Render += optionColorMixin;
        // var swapRoutineMethod = typeof(OuiChapterPanel)
        //     .GetMethod(nameof(OuiChapterPanel.SwapRoutine), BindingFlags.NonPublic | BindingFlags.Instance).GetStateMachineTarget();
        // hooks.Add(new ILHook(
        //     swapRoutineMethod, il => swapRoutineMixin(il, swapRoutineMethod.DeclaringType)));
        // new ILHook(typeof(OuiChapterPanel).GetMethod(nameof(OuiChapterPanel.StartRoutine), bindingFlags).GetStateMachineTarget(), YourHookMethod);

        // On.Celeste.OuiChapterPanel.Start += startMixin;
        // On.Celeste.OuiChapterPanel.Leave += leaveMixin;
        // IL.Celeste.OuiChapterPanel.Render += renderMixin;
        // On.Celeste.OuiChapterPanel.GetModeHeight += getHeightMixin;
        // On.Celeste.OuiChapterPanel.Update += customHeartUpdate;
        // On.Celeste.OuiChapterPanel.StartRoutine += customStartRoutine;
        // On.Celeste.LevelEnter.Go += customLevelEnter;
        // IL.Celeste.Maddy3D.SetRunAnim += textureMixin;
        // On.Celeste.OuiChapterPanel.Enter += coverInit;
        // On.Celeste.OuiChapterPanel.IsStart += setRoot;
        //
        hooks.Add(new ILHook(
            typeof(OuiChapterPanel).GetMethod("orig_Update", BindingFlags.Public | BindingFlags.Instance),
            updateMixin));
        // hooks.Add(new ILHook(
        //     typeof(Overworld).GetMethod("orig_Update", BindingFlags.Public | BindingFlags.Instance),
        //     blockMaddyReset));
        // hooks.Add(new ILHook(
        //     typeof(OuiChapterPanel).GetMethod("orig_DrawCheckpoint", BindingFlags.NonPublic | BindingFlags.Instance),
        //     drawCheckpointMixin));
    }

    public static void Unload() {
        On.Celeste.OuiChapterPanel.SwapRoutine -= swapMixin;
        IL.Celeste.OuiChapterPanel.Reset -= resetMixin;
        IL.Celeste.OuiChapterPanel.Option.Render -= optionColorMixin;
        // On.Celeste.OuiChapterPanel.Start -= startMixin;
        // On.Celeste.OuiChapterPanel.Leave -= leaveMixin;
        // IL.Celeste.OuiChapterPanel.Render -= renderMixin;
        // On.Celeste.OuiChapterPanel.GetModeHeight -= getHeightMixin;
        // On.Celeste.OuiChapterPanel.Update -= customHeartUpdate;
        // On.Celeste.OuiChapterPanel.StartRoutine -= customStartRoutine;
        // On.Celeste.LevelEnter.Go -= customLevelEnter;
        // IL.Celeste.Maddy3D.SetRunAnim -= textureMixin;
        // On.Celeste.OuiChapterPanel.Enter -= coverInit;
        // On.Celeste.OuiChapterPanel.IsStart -= setRoot;

        foreach(var hook in hooks) hook.Dispose();
    }

    private static bool isCustom(OuiChapterPanel self) {
	    return ReallyBigHelperModule.chapterData.ContainsKey(self.Area.SID);
    }
    private static bool isCustom(OuiChapterPanel.Option self) {
	    return isCustom(self, out _);
    }
    private static bool isCustom(OuiChapterPanel.Option self, out CheckpointMetadata.RBHPos pos) {
	    pos = CheckpointMetadata.RBHPos.GetRBHPos(self);
	    return pos != null;
    }

    /**
     * current and next are the selected options
     */
    private static IEnumerator SwapOption(OuiChapterPanel self, OuiChapterPanel.Option current, OuiChapterPanel.Option next, bool vertical) {
	    return SwapOption(self, current, CheckpointMetadata.RBHPos.GetRBHPos(next), vertical);
    }
    /**
     * current and next are the selected options
     */
    private static IEnumerator SwapOption(OuiChapterPanel self, OuiChapterPanel.Option current, CheckpointMetadata.RBHPos nextPos, bool vertical) {
	    return SwapOption(self, CheckpointMetadata.RBHPos.GetRBHPos(current), nextPos, vertical);
    }

    /**
     * current and next are the selected options
     */
    private static IEnumerator SwapOption(OuiChapterPanel self, CheckpointMetadata.RBHPos currentPos, CheckpointMetadata.RBHPos nextPos, 
	    bool vertical, bool instant=false) {
	    int toHeight = nextPos.Height;
	    float fromHeight = self.height;
	    self.resizing = true;
	    if(fromHeight != toHeight) self.PlayExpandSfx(fromHeight, toHeight);
	    float offset = 800f;
	    float p;
	    if(!instant)
		    for (p = 0.0f; p < 1.0; p += Engine.DeltaTime * 4f) {//goes halfway
				yield return null;
				self.contentOffset.X = (float) (440.0 + offset * (double) Ease.CubeIn(p));
				self.height = MathHelper.Lerp(fromHeight, toHeight, Ease.CubeOut(p * 0.5f));
		    }

	    // self.selectingMode = nextPos.parent == null;
	    if (vertical) {
		    self.checkpoints.Clear();
			foreach (var checkpoint in nextPos.parent.GetDisplayedChapters(self.Area))
				self.checkpoints.Add(checkpoint.CreateOption(self.Area));

			for (int index = 0; index < self.options.Count; ++index)
				self.options[index].SlideTowards(index, self.options.Count, true);
			
			// todo: store this kinda
			// if (!self.RealStats.Modes[(int) self.Area.Mode].Completed && !SaveData.Instance.DebugMode && !SaveData.Instance.CheatMode) {
			// 	self.option = self.checkpoints.Count - 1;
			// 	for (int index = 0; index < self.checkpoints.Count - 1; ++index)
			// 	    self.options[index].CheckpointSlideOut = 1f;
			// }else self.option = 0;
			self.option = 0;
	    }
	    self.options[self.option].Pop = 1f;
	    if(!instant)
		    for (p = 0.0f; p < 1.0; p += Engine.DeltaTime * 4f) {//goes the rest of the halfway
				yield return null;
				self.height = MathHelper.Lerp(fromHeight, toHeight, Ease.CubeOut(Math.Min(1f, (float) (0.5 + p * 0.5))));
				self.contentOffset.X = (float) (440.0 + offset * (1.0 - Ease.CubeOut(p)));
		    }
	    self.contentOffset.X = 440f;
	    self.height = toHeight;
	    self.Focused = true;
	    self.resizing = false;
    }

    private static IEnumerator swapMixin(On.Celeste.OuiChapterPanel.orig_SwapRoutine orig, OuiChapterPanel self) {
        if (!isCustom(self)) {
            yield return new SwapImmediately(orig(self));
            // return new SwapImmediately(SwapOption(self, self, true));
        }
    }
    
    private static void updateMixin(ILContext ctx) {
        var cursor = new ILCursor(ctx);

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
	    if(isCustom(self)) {
		    self.Add(new Coroutine(SwapOption(self, self.options[self.option], 
			    self.options[self.option + (left ? 1 : -1)], false)));
		    return true;
	    }

	    return false;
    }

    private static bool OnConfirm(bool normalExecution, OuiChapterPanel self) {
	    if (!normalExecution || !isCustom(self)) return normalExecution;
	    
	    var final = CheckpointMetadata.RBHPos.GetRBHPos(self.options[self.option]);
	    if (final == null) return false;
	    
	    if (final.Id != -1) {
		    self.Start(final.StartLevel(self.Area));
	    }else if(final.Chapters.Count>0){
		    self.Add(new Coroutine(SwapOption(self, self.options[self.option],
			    final.Chapters[0], true)));
	    }
	    return false;
    }
    private static bool OnCancel(bool normalExecution, OuiChapterPanel self) {
	    if (!normalExecution || !isCustom(self)) return normalExecution;
	    
	    var final = CheckpointMetadata.RBHPos.GetRBHPos(self.options[self.option]);
	    if (final == null) return false;
	    
	    if (final.parent.parent == null) {
		    self.Overworld.Goto<OuiChapterSelect>();
	    }else{
		    self.Add(new Coroutine(SwapOption(self, self.options[self.option],
			    final.parent, true)));
	    }
	    return false;
    }
    
    // On.Celeste.OuiChapterPanel.Reset -= populateStartTab;
    private static void resetMixin(ILContext ctx) {
	    var cursor = new ILCursor(ctx);

	    // IL_00b7: ldarg.0      // this
	    // IL_00b8: ldarg.0      // this
	    // IL_00b9: callvirt     instance int32 Celeste.OuiChapterPanel::GetModeHeight()
	    cursor.GotoNext(MoveType.Before,
		    instr => instr.MatchLdarg0(),
		    instr => instr.MatchLdarg0(),
		    instr => instr.MatchCallvirt<OuiChapterPanel>("GetModeHeight"));
	    cursor.EmitLdarg0();
	    cursor.EmitDelegate(initPanel);
	    var jumpBack = cursor.Next;
	    
	    // IL_024a: ldarg.0      // this
	    // IL_024b: ldc.i4.1
	    // IL_024c: stfld        bool Celeste.OuiChapterPanel::selectingMode
	    cursor.GotoNext(MoveType.After, instr => instr.MatchStfld<OuiChapterPanel>("selectingMode"));
	    var endLabel = cursor.MarkLabel();
	    
	    cursor.Goto(jumpBack, MoveType.Before);
	    cursor.EmitBrtrue(endLabel);
    }

    private static bool initPanel(OuiChapterPanel self) {
	    if (!isCustom(self)) return false;
	    // var pos = CheckpointMetadata.RBHPos.GetRBHPos(self.options[self.option]);

		self.checkpoints.Clear();
		self.selectingMode = false;
		if (ReallyBigHelperModule.chapterData.TryGetValue(self.Area.SID, out var meta)) {
			var visible = meta.Cleaned.Chapters.Find(chapter => chapter.shouldShow(self.Area));
			SwapOption(self, visible, visible, true, true).MoveNext();
		}


		return true;
    }

    private static void optionColorMixin(ILContext ctx) {
	    var cursor = new ILCursor(ctx);
	    
	    // IL_00d9: call         valuetype [FNA]Microsoft.Xna.Framework.Color [FNA]Microsoft.Xna.Framework.Color::get_White()
	    cursor.GotoNext(MoveType.After, instr => instr.MatchCall<Color>("get_White"));
	    cursor.EmitLdarg0();
	    cursor.EmitDelegate(customColor);
    }

    private static Color customColor(Color orig, OuiChapterPanel.Option self) {
	    if (!isCustom(self, out var pos)) return orig;
	    return pos.IconColor;
    }
    
    // private static void swapRoutineMixin(ILContext ctx, Type declaringType) {
    //     var cursor = new ILCursor(ctx);
    //     BindingFlags pub_nonpub_inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    //     // If the method is an instance method, you can emit the instance "this" with
    //     // cursor.Emit(OpCodes.Ldarg_0); 
    //     // cursor.Emit(OpCodes.Ldfld, declaringType.GetField("<>4__this", pub_nonpub_inst));
    //     
    //     //stfld        bool Celeste.OuiChapterPanel::selectingMode
    //     cursor.TryGotoNext(MoveType.Before, instr => 
    //         instr.MatchStfld<OuiChapterPanel>("selectingMode"));
    //     cursor.Emit(OpCodes.Ldloc_1); 
    //     cursor.EmitDelegate(setSelectingMode);
    //     
    //     // Often times, <>4__this will be turned into a local variable, check the method if that's a better option for you
    //
    //     // To emit any "locals" in an IEnumerator, those correspond with fields inside of this class, I will use CrushBlock.AttackSequence as an example:
    //     // see the image below
    //     // cursor.Emit(OpCodes.Ldarg_0); 
    //     // cursor.Emit(OpCodes.Ldfld, declaringType.GetField("<slowing>5__2", pub_nonpub_inst));
    //     // It's best to ignore the `state` and `current` variables, unless you already understand exactly what an IEnumerator is doing
    // }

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
    //
    // public static bool canShowCheckpoint(AreaKey area, List<string> names, int index) {
    //     if (index == 0) return true;
    //     if (index < 0 || index >= names.Count) return false;
    //     return SaveData.Instance.Areas_Safe[area.ID]
    //         .Modes[(int)area.Mode].Checkpoints.Contains(names[index]);
    // }
    // //this could be done with il hooks. but why
    // private static float targetHeight;
    // private static CheckpointMetadata.RBHPos prevOption = null;
    // private static IEnumerator swapMixin(On.Celeste.OuiChapterPanel.orig_SwapRoutine orig, OuiChapterPanel self) {
    //     if (!ReallyBigHelperModule.chapterData.ContainsKey(self.Area.SID)) {
    //         yield return new SwapImmediately(orig(self));
    //     } else {
    //         if (self.option < 0) self.option = 0;
    //         else if (self.option >= self.options.Count) self.option = self.options.Count - 1;
    //         
    //         var fromHeight = self.height;
    //         targetHeight = 540;
    //         if (self.selectingMode != storedFakeSwap.Contains(self)) {
    //             if(positions.TryGetValue(self, out var position) || isRoot(self, ref position)) {
    //                 position.transitionAmt = 1;
    //
    //                 var first = true;
    //                 foreach (var chapter in position.Chapters) {
    //                     if (chapter.selected || first) {
    //                         switch (chapter.displayType) {
    //                             case CheckpointMetadata.DisplayType.INFO: targetHeight = 540; break;
    //                             case CheckpointMetadata.DisplayType.PREVIEW: targetHeight = 730; break;
    //                             default: targetHeight = 300; break;
    //                         }
    //
    //                         if (chapter.selected) break;
    //                     }
    //
    //                     first = false;
    //                 }
    //             }
    //         }
    //         self.resizing = true;
    //         self.PlayExpandSfx(fromHeight, targetHeight);
    //         var offset = 800f;
    //         float p;
    //         for (p = 0.0f; p < 1.0; p += Engine.DeltaTime * 4f) {
    //             yield return null;
    //             self.contentOffset.X = (float)(440.0 + offset * Ease.CubeIn(p));
    //             //self.height = MathHelper.Lerp(fromHeight, toHeight, Ease.CubeOut(p * 0.5f));
    //         }
    //         
    //         if (!storedFakeSwap.Remove(self))
    //             self.selectingMode = !self.selectingMode;
    //         
    //         if (!self.selectingMode) {
    //             if(positions.TryGetValue(self, out var position) || isRoot(self, ref position)) {
    //                 self.checkpoints.Clear();
    //
    //                 var checkpointNames = new List<string>();
    //                 checkpointNames.Add(null);
    //                 foreach (var checkpoint in AreaData.Get(self.Area).Mode[(int)self.Area.Mode].Checkpoints)
    //                     checkpointNames.Add(checkpoint.Level);
    //
    //                 foreach (var section in position.Chapters) {
    //                     if (!SaveData.Instance.DebugMode && !SaveData.Instance.CheatMode) {
    //                         if (section.Chapters.Count > 0) {
    //                             var valid = false;
    //                             foreach (var id in section.allIds()) {
    //                                 if (canShowCheckpoint(self.Area, checkpointNames, id)) {
    //                                     valid = true;
    //                                     break;
    //                                 }
    //                             }
    //
    //                             if (!valid) {
    //                                 continue;
    //                             }
    //                         }
    //                         else if (!canShowCheckpoint(self.Area, checkpointNames, section.id)) {
    //                             continue;
    //                         }
    //                     }
    //
    //                     var textLabel = section.text;
    //                     if (textLabel == null && section.Chapters.Count == 0 &&
    //                         section.id >= 0 && section.id < checkpointNames.Count) {
    //                         textLabel = checkpointNames[section.id];
    //                     }
    //
    //                     self.checkpoints.Add(section.getOption(self, position, textLabel,
    //                         (section.id >= 0 && section.id < checkpointNames.Count)
    //                             ? checkpointNames[section.id]
    //                             : null, checkpointNames));
    //                 }
    //
    //                 self.option = self.checkpoints.Count - 1;
    //                 for (int i = 0; i < position.Chapters.Count; i++) {
    //                     if (position.Chapters[i].selected) {
    //                         self.option = i;
    //                         break;
    //                     }
    //                 }
    //
    //                 if (self.option >= self.options.Count) self.option = self.options.Count - 1; //todo
    //
    //                 for (var index = 0; index < self.checkpoints.Count - 1; ++index)
    //                     self.options[index].CheckpointSlideOut = 1f;
    //                 for (var index = 0; index < self.options.Count; ++index)
    //                     self.options[index].SlideTowards(index, self.options.Count, true);
    //
    //                 targetHeight = self.GetModeHeight();
    //             }
    //         }
    //
    //         self.options[self.option].Pop = 1f;
    //         for (p = 0.0f; p < 1.0; p += Engine.DeltaTime * 4f) {
    //             yield return null;
    //             //self.height = MathHelper.Lerp(fromHeight, toHeight, Ease.CubeOut(Math.Min(1f, (float)(0.5 + p * 0.5))));
    //             self.contentOffset.X = (float)(440.0 + offset * (1.0 - Ease.CubeOut(p)));
    //         }
    //
    //         self.contentOffset.X = 440f;
    //         //self.height = toHeight;
    //         self.Focused = true;
    //         self.resizing = false;
    //     }
    // }
    //
    // private static bool[] getBerryList(OuiChapterPanel self, CheckpointMetadata.Final position, out int trueBerryCount) {
    //     var mode = (int) self.Area.Mode;
    //     var subchapterIds = position.allIds().ToList().FindAll(id => id>=0);
    //
    //     ReallyBigHelperModule.SaveData.getAreaData(self.Area.SID);
    //     trueBerryCount = ReallyBigHelperModule.SaveData.getAreaData(self.Area.SID)
    //         .getSpecialCount(position.allIds().ToList());
    //
    //     var length = 0;
    //     for (int i = 0; i < subchapterIds.Count; i++) {
    //         length += subchapterIds[i] != 0
    //             ? self.Data.Mode[mode].Checkpoints[subchapterIds[i] - 1].Strawberries
    //             : self.Data.Mode[mode].StartStrawberries;
    //     }
    //
    //     var berryList = new bool[length];
    //     int index = 0;
    //     for(int i=0;i<subchapterIds.Count;i++) {
    //         length=subchapterIds[i] != 0
    //             ? self.Data.Mode[mode].Checkpoints[subchapterIds[i] - 1].Strawberries
    //             : self.Data.Mode[mode].StartStrawberries;
    //
    //         for (int i2 = 0; i2 < length;i2++) {
    //             EntityData entityData = self.Data.Mode[mode].StrawberriesByCheckpoint[subchapterIds[i], i2]; // Changed from 0 to make the polaroid berries work correctly
    //             foreach (EntityID strawberry in self.RealStats.Modes[mode].Strawberries) {
    //                 if (entityData != null && entityData.Level.Name == strawberry.Level &&
    //                     entityData.ID == strawberry.ID) {
    //                     trueBerryCount++;
    //                     berryList[index] = true;
    //                     break;
    //                 }
    //             }
    //
    //             index++;
    //         }
    //     }
    //
    //     return berryList;
    // }
    //
    // private static void drawCheckpointMixin(ILContext ctx) {
    //     var cursor = new ILCursor(ctx);
    //     // IL_000d: callvirt     instance class Monocle.MTexture Celeste.OuiChapterPanel::GetCheckpointPreview(valuetype Celeste.AreaKey, string)
    //     cursor.GotoNext(MoveType.After, instr =>
    //         instr.MatchCallvirt<OuiChapterPanel>("GetCheckpointPreview"));
    //     cursor.EmitLdarg2();
    //     cursor.EmitLdarg0();
    //     cursor.EmitDelegate(polaroidCustomPolaroid);
    //     
    //     // IL_012e: ldfld        bool Celeste.SaveData::DebugMode
    //     cursor.GotoNext(MoveType.After, instr => instr.MatchLdfld<SaveData>("DebugMode"));
    //     cursor.EmitPop();
    //     cursor.EmitLdcI4(1);
    //     
    //     // IL_0240: ldloc.1      // checkpointRotation
    //     // IL_0241: ldc.r4       1
    //     // IL_0246: call         valuetype [FNA]Microsoft.Xna.Framework.Vector2 Monocle.Calc::AngleToVector(float32, float32)
    //     cursor.GotoNext(MoveType.After,
    //         instr => instr.MatchLdloc1(),
    //         instr => instr.MatchLdcR4(1),
    //         instr => instr.MatchCall("Monocle.Calc", "AngleToVector"));
    //     cursor.EmitLdarg2();
    //     cursor.EmitLdarg0();
    //     cursor.EmitLdloca(7);
    //     cursor.EmitLdloca(8);
    //     cursor.EmitDelegate(polaroidReplaceBerries);
    //     
    //     // IL_0292: ldfld        int32 Celeste.AreaData::CassetteCheckpointIndex
    //     // IL_0297: ldarg.3      // checkpointIndex
    //     // IL_0298: bne.un.s     IL_0300
    //     cursor.GotoNext(MoveType.After,
    //         instr => instr.MatchLdfld<AreaData>("CassetteCheckpointIndex"),
    //         instr => instr.MatchLdarg3(),
    //         instr => instr.MatchBneUn(out var _));
    //     cursor.GotoPrev(MoveType.Before, instr => instr.MatchBneUn(out var _));
    //     cursor.EmitPop();
    //     cursor.EmitPop();
    //     cursor.EmitLdcI4(0);
    //     cursor.EmitLdcI4(1);
    // }
    //
    // private static MTexture polaroidCustomPolaroid(MTexture orig, OuiChapterPanel.Option option, OuiChapterPanel self) {
    //     if (!(option is CustomCheckpointOption customOption)) return orig;
    //     return MTN.Checkpoints[Path.Join(self.Area.SID, customOption.position.text).Replace('\\', '/')];
    // }
    //
    // private static void polaroidReplaceBerries(OuiChapterPanel.Option option, OuiChapterPanel self,
    //     ref int length, ref bool[] strawberryArray) {
    //     if (!(option is CustomCheckpointOption customOption)) return;
    //     strawberryArray = getBerryList(self, customOption.position, out int _);
    //     length = strawberryArray.Length;
    // }
    //
    // private static void startMixin(On.Celeste.OuiChapterPanel.orig_Start orig, OuiChapterPanel self,
    //     string id) {
    //     if (id == null || id != reallyBigSectionName) {
    //         orig(self, id);
    //         return;
    //     }
    //
    //     var next = (self.options[self.option] as CustomCheckpointOption).position;
    //     if (next.Chapters.Count < 1) return;
    //
    //     foreach (var group in positions[self].Chapters) group.selected = false;
    //     positions[self] = next;
    //     positions[self].selected = true;
    //     storedFakeSwap.Add(self);//to counteract the swapping back
    //     prevOption = positions.TryGetValue(self, out var pos) ? pos : null;
    //     Audio.Play("event:/ui/world_map/chapter/level_select");
    //     self.Swap();
    // }
    //
    // private static IEnumerator leaveMixin(On.Celeste.OuiChapterPanel.orig_Leave orig, OuiChapterPanel self, Oui next) {
    //     positions.Remove(self);
    //     prevOption = null;
    //     optionsCorrect.Clear();
    //     return orig(self, next);
    // }
    //
    // private static void onLeftOrRight(OuiChapterPanel self) {
    //     if (positions.TryGetValue(self, out var position)) {
    //         position.transitionAmt = 1;
    //         targetHeight = self.GetModeHeight();
    //     }
    // }
    //
    // private static void clearRoot() {
    //     root = null;
    // }
    //
    // private static void setPrevOption(OuiChapterPanel self) {
    //     if (positions.TryGetValue(self, out var pos)) {
    //         // Changed because the old one crashed when not all checkpoints were unlocked
    //         prevOption = (self.checkpoints[self.option] as CustomCheckpointOption).position;
    //     }
    // }
    // private static void interceptBack(OuiChapterPanel self) {
    //     if (positions.ContainsKey(self)){
    //         storedFakeSwap.Add(self); //to couteract the swapping back
    //         foreach (var group in positions[self].Chapters) group.selected = false;
    //         positions[self].Chapters[self.option].selected = true;
    //         positions[self] = positions[self].parent;
    //     }
    // }
    // private static void updateMountain(OuiChapterPanel self) {
    //     var isCustomPos = positions.TryGetValue(self, out var position);
    //     var isCustomRoot = !isCustomPos && isRoot(self, ref position);
    //     
    //     if (isCustomPos || isCustomRoot) {
    //         if (storedFakeSwap.Contains(self)) return;
    //         // position?.Chapters[self.option]
    //         var selected = isCustomRoot ? position : position?.Chapters[self.option];
    //         
    //         var mountainData = selected?.GetMountain();
    //         if (mountainData != null) {
    //             self.Overworld.Mountain.EaseCamera(self.Area.ID,
    //                 self.EnteringChapter ? mountainData.Zoom.Convert() : mountainData.Select.Convert(),
    //                 null, true);
    //             self.Overworld.Mountain.Model.EaseState(mountainData.State);
    //
    //             if (mountainData != currentMountain) {
    //                 self.Overworld.Maddy.Hide();
    //                 currentMountain = mountainData;
    //             }else if(self.Overworld.Maddy.alpha == 0) {
    //                 self.Overworld.Maddy.Position = new Vector3(
    //                     mountainData.Cursor.Length >= 1 ? mountainData.Cursor[0] : 0, 
    //                     mountainData.Cursor.Length >= 2 ? mountainData.Cursor[1] : 0, 
    //                     mountainData.Cursor.Length >= 3 ? mountainData.Cursor[2] : 0);
    //                 self.Overworld.Maddy.Running();
    //             }
    //         }
    //         else {
    //             currentMountain = null;
    //             // self.Overworld.Maddy.Hide();
    //         }
    //         
    //         //--
    //
    //         if (position.transitionAmt!=0) { //!self.selectingMode && !self.resizing && 
    //             self.height = MathHelper.Lerp(self.height, targetHeight,
    //                 Ease.CubeOut((1 - position.transitionAmt)*0.5f));
    //             position.transitionAmt -= Engine.DeltaTime;
    //         }
    //
    //         if (position.transitionAmt < 0.001) {
    //             position.transitionAmt = 0;
    //         }
    //         
    //         //--
    //         
    //         // if(self.options[self.option] is CustomCheckpointOption customOption && customOption.position != null)
    //         //     updateBerryList(self, self.options[self.option] as CustomCheckpointOption);
    //     }
    //     else {
    //         currentMountain = null;
    //     }
    // }
    //
    // private static void textureMixin(ILContext ctx) {
    //     var cursor = new ILCursor(ctx);
    //
    //     cursor.GotoNext(MoveType.Before, instr => instr.MatchStloc0());
    //     cursor.EmitDelegate(customMarkerTexture);
    // }
    //
    // private static string customMarkerTexture(string dfault) {
    //     return currentMountain?.MarkerTexture ?? dfault;
    // }
    //
    // private static void renderMixin(ILContext ctx) {
    //     var cursor = new ILCursor(ctx);
    //     
    //     cursor.GotoNext(MoveType.Before,
    //         instr => instr.MatchStloc(2));
    //     cursor.Emit(OpCodes.Ldarg_0);
    //     cursor.Emit(OpCodes.Ldc_I4_1);
    //     cursor.EmitDelegate(reskinCard);
    //
    //     cursor.GotoNext(MoveType.Before,
    //         instr => instr.MatchStloc(3));
    //     cursor.Emit(OpCodes.Ldarg_0);
    //     cursor.Emit(OpCodes.Ldc_I4_0);
    //     cursor.EmitDelegate(reskinCard);
    //     
    //     // cursor.GotoNext(MoveType.After, instr =>
    //     //     instr.MatchLdfld<OuiChapterPanel>("selectingMode"));
    //     // cursor.EmitLdarg0();
    //     // cursor.EmitDelegate(shouldCustomRender);
    //
    //     cursor.GotoNext(MoveType.Before, instr =>
    //         instr.Next.Next.MatchLdfld<OuiChapterPanel>("strawberries"));
    //     cursor.EmitLdarg0();
    //     cursor.EmitDelegate(CustomRender);
    //     
    //     // cursor.GotoNext(MoveType.After, instr =>
    //     //     instr.MatchLdfld<OuiChapterPanel>("selectingMode"));
    //     // cursor.EmitLdarg0();
    //     // cursor.EmitDelegate(disableRender);
    // }
    // private static bool shouldCustomRender(bool orig, OuiChapterPanel self) {
    //     return self == root ? true : orig;
    // }
    //
    // private static Sprite customHeartSprite1;
    // private static Sprite customHeartSprite2;
    // private static string customHeartID1;
    // private static string customHeartID2;
    //
    // private static bool shouldShowHeart(CheckpointMetadata.RBHPos position, AreaKey area, out bool mhh) {
    //     mhh = false;
    //     switch (position.showHeartWhen) {
    //         case "default":
    //             if(position.MHH_HeartID != null) {
    //                 if (ReallyBigHelperModule.hasMultiHeartCached &&
    //                     position.MHH_HeartDisplayPath != null) {
    //                     if (MHHFeatures.heartIsCollected(AreaData.Get(area), position.MHH_HeartID)) {
    //                         mhh = true;
    //                         return true;
    //                     }
    //                 }
    //                 return false;
    //             }
    //
    //             return SaveData.Instance.GetAreaStatsFor(area).Modes[(int)area.Mode].HeartGem;
    //         case "moonberry":
    //             return ReallyBigHelperModule.SaveData.getAreaData(area.SID)
    //                 .hasBerry(ReallyBigHelperSaveData.SpecialBerryType.MOONBERRY,
    //                     position.allIds().ToList().FindAll(id => id >= 0));
    //         case "all children": 
    //             foreach(var child in position.Chapters)
    //                 if (!shouldShowHeart(child, area, out mhh))
    //                     return false;
    //             return true;
    //         case "any children": 
    //             foreach(var child in position.Chapters)
    //                 if (shouldShowHeart(child, area, out mhh))
    //                     return true;
    //             return false;
    //     }
    //
    //     return false;
    // }
    // private static void renderInsides(CheckpointMetadata.RBHPos option, OuiChapterPanel self,
    //     ref Sprite heartSprite, ref string heartID, CheckpointMetadata.RBHPos position) {
    //     if (position == null) return;
    //     switch (position.DisplayType) {
    //         case CheckpointMetadata.DisplayTypes.INFO:
    //             self.deaths.Visible = true;
    //             var xOffs = 800 * Ease.CubeIn(transitionAmt);
    //
    //             var drawnHeart = false;
    //             var heartPos = self.contentOffset + new Vector2(xOffs, 170f) + self.heartOffset;
    //             self.heart.Position = new Vector2(9999, 9999);
    //             if (shouldShowHeart(position, self.Area, out var mhh)) {
    //                 switch (position.ShowHeartWhen) {
    //                     case "default":
    //                         if (mhh) {
    //                             if (heartSprite == null || heartID != position.MHH_HeartID) {
    //                                 heartSprite = GFX.GuiSpriteBank.Create(position.HeartTexture);
    //                                 heartID = position.MHH_HeartID;
    //                             }
    //                         }else {
    //                             self.heart.Position = heartPos;
    //                             heartSprite = null;
    //                             heartID = null;
    //                         }
    //                         break;
    //                     case "moonberry":
    //                         if (heartSprite == null || heartID != position.HeartTexture) {
    //                             heartSprite = GFX.GuiSpriteBank.Create(position.HeartTexture);
    //                             heartID = position.HeartTexture;
    //                         }
    //                         break;
    //                     case "all children": 
    //                     case "any children":
    //                         self.heart.Position = heartPos;
    //                         heartSprite = null;
    //                         heartID = null;
    //                         break;
    //                 }
    //                 
    //                 self.strawberriesOffset = new Vector2(120f, -40f);
    //                 self.deathsOffset = new Vector2(120f, 40.0f);
    //             }else {
    //                 self.strawberriesOffset = new Vector2(0f, -40f);
    //                 self.deathsOffset = new Vector2(0f, 40.0f);
    //                 heartSprite = null;
    //                 heartID = null;
    //             }
    //             if (heartSprite != null) {
    //                 if(!heartSprite.Animating) heartSprite.Play("spin");
    //                 heartSprite.Position = heartPos + self.Position;
    //                 heartSprite.Render();
    //             }
    //
    //             self.strawberries.Position =
    //                 self.contentOffset + new Vector2(xOffs, 170f) + self.strawberriesOffset;
    //             self.deaths.Position = self.contentOffset + new Vector2(xOffs, 170f) + self.deathsOffset;
    //
    //             var berries = getBerryList(self, position, out int berryCount);
    //             self.strawberries.Amount = berryCount;
    //             self.deaths.icon = position.DeathIcon;
    //             self.deaths.Amount = ReallyBigHelperModule.SaveData.getAreaData(self.Area.SID)
    //                 .getDeaths(position.allIds().ToList().FindAll(id => id>=0));
    //             self.deaths.flashTimer = 0;
    //             self.Components.Render();
    //
    //             break;
    //         case CheckpointMetadata.DisplayTypes.PREVIEW:
    //             self.deaths.Visible = false;
    //             if(option != null) {
    //                 self.DrawCheckpoint(self.Position + new Vector2(440 + 800 * Ease.CubeIn(transitionAmt), 340f),
    //                     option, self.option);
    //             }
    //             break;
    //         case CheckpointMetadata.DisplayTypes.NONE: 
    //             self.deaths.Visible = false;
    //             break;
    //     }
    // }
    //
    // private static bool CustomRender(bool orig, OuiChapterPanel self) {
	   //  if (!isCustom(self.options[self.option], out var position)) {
		  //   self.strawberries.Amount = self.DisplayedStats.Modes[(int) self.Area.Mode].TotalStrawberries;
		  //   self.strawberries.OutOf = self.Data.Mode[(int) self.Area.Mode].TotalStrawberries;
		  //   return orig;
	   //  }
    //
	   //  var transitionAmt = (self.contentOffset.X - 440) / 800;
		  //   // this.contentOffset.X = (float) (440.0 + (double) offset * (double) Ease.CubeIn(p));
    //     if (self.option % 2 == 0) {
    //         renderInsides(prevOption, Math.Clamp(1 - transitionAmt, 0, 0.25f) * 4, self,
    //             ref customHeartSprite1, ref customHeartID1, prevOption ?? position);
    //         renderInsides(position, (Math.Clamp(transitionAmt, 0.75f, 1) - 0.75f) * 4, self,
    //             ref customHeartSprite2, ref customHeartID2, position);
    //     }else {
    //         renderInsides(prevOption, Math.Clamp(1 - transitionAmt, 0, 0.25f) * 4, self,
    //             ref customHeartSprite2, ref customHeartID2, prevOption ?? position);
    //         renderInsides(position, (Math.Clamp(transitionAmt, 0.75f, 1) - 0.75f) * 4, self,
    //             ref customHeartSprite1, ref customHeartID1, position);
    //     }
    //
    //     return false;
    // }
    //
    // private static string lastTopCard = "areaselect/cardtop";
    // private static string lastTCard = "areaselect/card";
    // private static MTexture reskinCard(MTexture orig, OuiChapterPanel self, bool top) {
	   //  if (!isCustom(self)) return orig;
    //
	   //  var position = CheckpointMetadata.RBHPos.GetRBHPos(self.options[self.option]);
    //
	   //  if(position != null) {
		  //   var allBerryData = ReallyBigHelperModule.SaveData.getAreaData(self.Area.SID).specialBerryData;
		  //   foreach (PanelStyle style in position.PanelColor) {
			 //    foreach (var specialBerry in position.specialBerries) {
				//     if(specialBerry.GetBerryType() == style.GetBerry() && 
				//        allBerryData.TryGetValue(specialBerry.CollectedCheckpoint, out var theseBerries) &&
				//        theseBerries.Contains(specialBerry.GetBerryType()))
				// 	    return GFX.Gui[top ? style.TopTexture : style.Texture];
			 //    }
		  //   }
	   //  }
	   //  return GFX.Gui[top ? "areaselect/cardtop" : "areaselect/card"];
    // }
    //
    // private static void customHeartUpdate(On.Celeste.OuiChapterPanel.orig_Update orig, OuiChapterPanel self) {
    //     if (self.initialized) {
    //         if(customHeartSprite1!=null) customHeartSprite1.Update();
    //         if(customHeartSprite2!=null) customHeartSprite2.Update();
    //     }
    //     orig(self);
    // }
    //
    // public static CheckpointMetadata.Final EnteringPosition;
    // private static IEnumerator customStartRoutine(On.Celeste.OuiChapterPanel.orig_StartRoutine orig, OuiChapterPanel self, string checkpoint) {
    //     if (positions.TryGetValue(self, out var position) && position.Chapters.Count>0) {
    //         EnteringPosition = position.Chapters.Find(final => final.customOption != null && final.customOption.CheckpointLevelName == checkpoint);
    //     } else {
    //         EnteringPosition = null;
    //     }
    //
    //     yield return new SwapImmediately(orig(self, checkpoint));
    // }
    //
    // private static void customLevelEnter(On.Celeste.LevelEnter.orig_Go orig, Session session, bool fromSaveData) {
    //     while (EnteringPosition != null) {
    //         foreach(var flag in EnteringPosition.flags)
    //             session.SetFlag(flag);
    //         EnteringPosition = EnteringPosition.parent;
    //     }
    //     EnteringPosition = null;
    //     prevOption = null;
    //
    //     orig(session, fromSaveData);
    // }
    //
    // private static bool disableRender(bool orig, OuiChapterPanel self) {
    //     if (self.options.Count == 0 || !(self.options[0] is CustomCheckpointOption)) {
    //         return orig;
    //     }
    //
    //     return true;//dont render
    // }
    //
    // private static int getHeightMixin(On.Celeste.OuiChapterPanel.orig_GetModeHeight orig, OuiChapterPanel self) {
    //     if (positions.ContainsKey(self)) {
    //         if (self.option >= 0 && self.option < self.options.Count) {
    //             switch ((self.options[self.option] as CustomCheckpointOption)?.position.displayType) {
    //                 case CheckpointMetadata.DisplayType.INFO: return 540;
    //                 case CheckpointMetadata.DisplayType.PREVIEW: return 730;
    //                 case CheckpointMetadata.DisplayType.NONE: return 300;
    //             }
    //         }
    //
    //         return 540;
    //     }
    //
    //     return orig(self);
    // }
    //
    // private static OuiChapterPanel root = null;
    // private static IEnumerator coverInit(On.Celeste.OuiChapterPanel.orig_Enter orig, OuiChapterPanel self, Oui from) {
    //     root = self;
    //     prevOption = null;
    //     return new SwapImmediately(orig(self, from));
    // }
    //
    // private static bool isRoot(OuiChapterPanel self) {
    //     if (self == root && root != null) {
    //         return ReallyBigHelperModule.chapterData.TryGetValue(self.Area.SID, out var meta) &&
    //                meta[(int)self.Area.Mode].Root() != null;
    //     }
    //
    //     return false;
    // }
    // private static bool isRoot(OuiChapterPanel self, ref CheckpointMetadata.Final pos) {
    //     var isReallyRoot = isRoot(self);
    //     if(isReallyRoot)
    //         pos=ReallyBigHelperModule.chapterData.TryGetValue(self.Area.SID, out var meta) ? meta[(int)self.Area.Mode].Root() : null;
    //     return isReallyRoot;
    // }
    //
    // private static bool setRoot(On.Celeste.OuiChapterPanel.orig_IsStart orig, OuiChapterPanel self, Overworld overworld, Overworld.StartMode start) {
    //     var toReturn = orig(self, overworld, start);
    //     if (toReturn) root = self;
    //     return toReturn;
    // }
}
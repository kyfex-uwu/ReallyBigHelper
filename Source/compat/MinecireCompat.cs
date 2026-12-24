using System.Collections.Generic;
using Celeste.Mod.MinecireHelper.Entities;
using MonoMod.RuntimeDetour;

namespace Celeste.Mod.ReallyBigHelper;

public class MinecireCompat {
	private static List<Hook> hooks = new();
	public static void Load() {
		
	}

	public static void Unload() {
		
	}
	
	public static ReallyBigHelperSaveData.SpecialBerryType? getBerryType(Strawberry berry) {
		if (berry is BronzeBerry) return ReallyBigHelperSaveData.SpecialBerryType.BRONZE;
		return null;
	}
}
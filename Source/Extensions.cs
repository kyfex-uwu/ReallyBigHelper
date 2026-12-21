using System;

namespace Celeste.Mod.ReallyBigHelper;

public static class Extensions {
	public static T? TryGet<T>(this T[] list, int index) {
		if (index >= 0 && index < list.Length) return list[index];
		return (T)(object)null;
	}
}
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Celeste.Mod.Meta;
using Microsoft.Xna.Framework;
using Monocle;
using MonoMod.Utils;

namespace Celeste.Mod.ReallyBigHelper;

public class ThemeData {
    public string TabColor;

    public string IconColor;

    public string TabTexture;

    public static Dictionary<string, ThemeData> Apply(Dictionary<string, ThemeData> custom) {
        var toReturn = new Dictionary<string, ThemeData>{
            {"checkpoint", new ThemeData{
                IconColor = "172B48",
            }},
            {"easy", new ThemeData{
                IconColor = "273d5c",
            }},
            {"hard", new ThemeData{
                IconColor = "161c4a",
            }},
            {"startpoint", new ThemeData{
                IconColor = "432007",
            }},
            {"checkpoints", new ThemeData{
                IconColor = "311748",
            }},
            {"circle", new ThemeData{
                IconColor = "2A5312",
            }},
            {"heart", new ThemeData{
                IconColor = "8F226D",
            }},
            {"berry", new ThemeData{
                IconColor = "5C151A",
            }},
            
            {"/play", new ThemeData{
                IconColor = "FFFFFF",
            }},
            {"/bside", new ThemeData{
                IconColor = "FFFFFF",
            }},
            {"/cside", new ThemeData{
                IconColor = "FFFFFF",
            }},
            {"/pico8", new ThemeData{
                IconColor = "FFFFFF",
            }},
            {"/exit", new ThemeData{
                IconColor = "FFFFFF",
            }},
            {"/credits", new ThemeData{
                IconColor = "FFFFFF",
            }},
            {"/journal", new ThemeData{
                IconColor = "FFFFFF",
            }},
            {"/options", new ThemeData{
                IconColor = "FFFFFF",
            }},
        };
        
        foreach (var (key, data) in custom) {
            toReturn[key] = data;
        }

        return toReturn;
    }
}

public class PanelStyle
{
    private ReallyBigHelperSaveData.SpecialBerryType? _berry;
    public string Texture;
    public string TopTexture;

    public string Berry {
        set => this._berry = ReallyBigHelperSaveData.fromText(value);
    }

    public ReallyBigHelperSaveData.SpecialBerryType? GetBerry() => this._berry;
}


public class ChapterMeta : CheckpointMetadata {
    public Dictionary<string, ThemeData> Theme;
    public Dictionary<string, MapMetaCompleteScreen> EndScreens;

    public RBHPos Root() {
        return this.Cleaned; 
    }
    public void CleanupRoot() {
        if (this.Theme == null) this.Theme = new();
        this.Theme = ThemeData.Apply(this.Theme);

        Logger.Info("ReallyBigHelper", "cleaning chapters");
        this.Cleanup(this);
    }
    
    public MapMetaCompleteScreen GetCompleteScreen(string name) {
        return (this.EndScreens?.TryGetValue(name, out var screen) ?? false) ? screen : null;
    }
}
public class CheckpointMetadata {
    private RBHPos _Cleaned;

    public RBHPos Cleaned {
        protected set => this._Cleaned = value;
        get => this._Cleaned;
    }
    private static readonly double DarkenFactor = 0.4;

    public List<CheckpointMetadata> Chapters{
        set => Checkpoints = value;
    }
    public List<CheckpointMetadata> Checkpoints = new();
    public int CheckpointId = -1;
    public int ChapterId {
        set => CheckpointId = value;
    }
    public string DialogKey;
    public MapMetaMountain Mountain;

    public string MhhHeartId = null;

    public List<PanelStyle> PanelColor = [];

    public string TabColor;
    public string IconColor;

    private MTexture _icon;
    private string _iconName;
    public string Icon {
        set {
            var path = "areaselect/ReallyBigHelper/icons/" + value;
            if (value.StartsWith("/")) {
                switch (value.Substring(1)) {
                    case "backpack":
                    case "play":
                        path = "menu/play";
                        this._iconName = "/play";
                        break;
                    case "b":
                    case "bside":
                        path = "menu/remix";
                        this._iconName = "/bside";
                        break;
                    case "c":
                    case "cside":
                        path = "menu/rmx2";
                        this._iconName = "/cside";
                        break;
                    case "pico":
                    case "pico8":
                        path = "menu/pico8";
                        this._iconName = "/pico8";
                        break;
                    case "exit":
                    case "back":
                        path = "menu/exit";
                        this._iconName = "/exit";
                        break;
                    case "heart":
                    case "credits":
                        path = "menu/credits";
                        this._iconName = "/credits";
                        break;
                    case "journal":
                    case "book":
                        path = "menu/journal";
                        this._iconName = "/journal";
                        break;
                    case "settings":
                    case "options":
                    case "gear":
                        path = "menu/options";
                        this._iconName = "/options";
                        break;
                    default:
                        this._iconName = value;
                        break;
                }
            }else {
                this._iconName = value;
            }
            this._icon = GFX.Gui[path];
        }
    }
    private MTexture _deathIcon = GFX.Gui["collectables/skullBlue"];//todo: set based on a, b, or c side
    public string DeathIcon {
        set {
            var path = "collectables/ReallyBigHelper/" + value;
            if (value.StartsWith("/")) {
                switch (value.Substring(1)) {
                    case "a":
                    case "blue":
                        path = "collectables/skullBlue";
                        break;
                    case "b":
                    case "red":
                        path = "collectables/skullRed";
                        break;
                    case "c":
                    case "yellow":
                    case "gold":
                        path = "collectables/skullGold";
                        break;
                }
            }
            this._deathIcon = GFX.Gui[path];
        }
    }
    private string _strawberryIcon = "collectables/strawberry";
    public string StrawberryIcon {
        set {
            var path = "collectables/ReallyBigHelper/" + value;
            if (value.StartsWith("/")) {
                switch (value.Substring(1)) {
                    case "gold":
                    case "golden":
                        path = "collectables/goldBerry";
                        break;
                }
            }

            this._strawberryIcon = path;
        }
    }

    public string TabTexture;

    public enum DisplayTypes {
        INFO,
        PREVIEW,
        NONE
    }

    private DisplayTypes _displayType = DisplayTypes.NONE;
    public string DisplayType {
        set {
            switch (value.ToLower()) {
                case "info": 
                    this._displayType = DisplayTypes.INFO;
                    break;
                case "preview": 
                    this._displayType = DisplayTypes.PREVIEW;
                    break;
                case "none": 
                    this._displayType = DisplayTypes.NONE;
                    break;
            }
        }
    }

    public string ShowChapterWhen="";

    public class SpecialBerryIdentifier {
        public int CollectedCheckpoint;

        public string Type {
            set {
                this._type = ReallyBigHelperSaveData.fromText(value) ?? ReallyBigHelperSaveData.SpecialBerryType.GOLD;
            }
        }

        private ReallyBigHelperSaveData.SpecialBerryType _type;
        public ReallyBigHelperSaveData.SpecialBerryType GetBerryType() => this._type;
    }
    public List<SpecialBerryIdentifier> SpecialBerries = new();
    public string HeartTexture;
    public string ShowHeartWhen="default";

    public bool Large = false;
    
    //--

    public override string ToString() {
        return this.ToString(0);
    }
    public string ToString(int depth) {
        var depthStr = new string(' ', depth * 2);
        var chaptersStr = "";
        foreach (var chapter in this.Checkpoints) chaptersStr += $"\n{chapter.ToString(depth + 1)}";

        return
            $"{depthStr}---\n{depthStr}tabColor={this.TabColor}\n{depthStr}iconColor={this.IconColor
            }\n{depthStr}icon={this._icon.AtlasPath}\n{depthStr}tab={this.TabTexture}\n{depthStr}id=${this.CheckpointId
            }\n{depthStr}text={this.DialogKey}\n{depthStr}Chapters:{chaptersStr}";
    }

    private static string Darken(string color) {
        if (color == null) return null;
        while (color.Length < 6) color += "f";
        return
            ((int)Math.Round(int.Parse(color.Substring(0, 2), NumberStyles.HexNumber) * DarkenFactor)).ToString("X2") +
            ((int)Math.Round(int.Parse(color.Substring(2, 2), NumberStyles.HexNumber) * DarkenFactor)).ToString("X2") +
            ((int)Math.Round(int.Parse(color.Substring(4, 2), NumberStyles.HexNumber) * DarkenFactor)).ToString("X2") +
            color.Substring(6);
    }
    private static string Lighten(string color) {
        if (color == null) return null;
        while (color.Length < 6) color += "f";
        return
            ((int)Math.Round(255 - (255 - int.Parse(color.Substring(0, 2), NumberStyles.HexNumber)) * DarkenFactor))
            .ToString("X2") +
            ((int)Math.Round(255 - (255 - int.Parse(color.Substring(2, 2), NumberStyles.HexNumber)) * DarkenFactor))
            .ToString("X2") +
            ((int)Math.Round(255 - (255 - int.Parse(color.Substring(4, 2), NumberStyles.HexNumber)) * DarkenFactor))
            .ToString("X2") +
            color.Substring(6);
    }
    public RBHPos Cleanup(ChapterMeta root) {
        if (this.Checkpoints == null) this.Checkpoints = new();
        
        if (this._icon == null) {
            if (this.Checkpoints.Count == 0) {
                if (this.CheckpointId == 0)
                    this.Icon = "startpoint";
                else
                    this.Icon = "checkpoint";
            } else {
                this.Icon = "checkpoints";
            }
        }

        if (root.Theme.TryGetValue(this._iconName, out var v)) {
            this.IconColor ??= v.IconColor;
            this.TabColor ??= v.TabColor;
            this.TabTexture ??= v.TabTexture;
        }
        if (this.TabColor == null) {
            if (this.IconColor == null) {
                this.IconColor = "ffffff";
                this.TabColor = "ffffff";
            } else {
                this.TabColor = Lighten(this.IconColor);
            }
        }
        this.IconColor ??= Darken(this.TabColor);
        this.TabTexture ??= "chevron";

        if (this.Checkpoints.Count > 0) this.CheckpointId = -1;

        foreach (var chapter in this.Checkpoints) chapter.Cleanup(root);
        foreach(PanelStyle style in this.PanelColor) {
            style.Texture ??= style.GetBerry() switch {
                ReallyBigHelperSaveData.SpecialBerryType.SILVER => "CollabUtils2/chapterCard/card_silver",
                ReallyBigHelperSaveData.SpecialBerryType.GOLD => "areaselect/card_golden",
                ReallyBigHelperSaveData.SpecialBerryType.PLATINUM => "areaselect/ReallyBigHelper/cards/card_platinum",
                _ => "areaselect/card"
            };
            if(style.TopTexture == null) {
                string end = style.Texture.Split('/')[^1];
                if(end.StartsWith("card_")) {
                    style.TopTexture = string.Concat(style.Texture.AsSpan(0, style.Texture.Length - end.Length), "cardtop_", end.AsSpan(5));
                    continue;
                }
                style.TopTexture = "areaselect/cardtop";
            }
        }
        
        this.Cleaned = new RBHPos(
            Calc.HexToColor(this.TabColor ?? ""), Calc.HexToColor(this.IconColor ?? ""),
            GFX.Gui["areaselect/ReallyBigHelper/tabs/" + this.TabTexture], this._icon,
            this.CheckpointId, this.DialogKey, this._displayType,
            new List<RBHPos>(this.Checkpoints.Select(metadata => metadata.Cleaned)),
            this.Mountain, this.MhhHeartId,
            this.SpecialBerries, this.HeartTexture,
            this.ShowHeartWhen ?? "heart", this.PanelColor,
            this._deathIcon, this.ShowChapterWhen,
            this.Large, this._strawberryIcon);
        foreach (var chapter in this.Checkpoints) chapter.GiveParent(this.Cleaned);

        return this.Cleaned;
    }

    private void GiveParent(RBHPos parent) {
        this.Cleaned.parent = parent;
    }

    public record RBHPos {
        public List<RBHPos> Chapters = new();

        public MTexture Icon;

        public Color IconColor;
        public int Id;


        public MTexture TabTexture;
        public Color TabColor;
        public string DialogKey;
        public DisplayTypes DisplayType;

        public MapMetaMountain Mountain;

        public string MHH_HeartID;
        
        public List<SpecialBerryIdentifier> specialBerries;

        public List<PanelStyle> PanelColor = [];

        public string HeartTexture;
        public string ShowHeartWhen;
        
        public RBHPos parent;
        public MTexture DeathIcon;
        public string StrawberryIcon;
        
        public string ShowChapterWhen;
        public bool Large;

        public MapMetaMountain GetMountain() {
            if (this.Mountain == null) {
                if (this.parent == null) return null;
                return this.parent.GetMountain();
            }

            return this.Mountain;
        }

        public RBHPos(Color tabColor, Color iconColor,
            MTexture tab, MTexture icon,
            int id, string text, DisplayTypes DisplayTypes,
            List<RBHPos> chapters, MapMetaMountain mountain,
            string mhhId,
            List<SpecialBerryIdentifier> specialBerries,
            string heartTexture, string showHeartWhen, List<PanelStyle> panelColor,
            MTexture deathIcon, string showChapterWhen,
            bool large,
            string strawberryIcon) {
            this.TabColor = tabColor;
            this.IconColor = iconColor;
            this.TabTexture = tab;
            this.Icon = icon;
            this.Id = Math.Max(id,-1);
            this.DialogKey = text;
            this.DisplayType = DisplayTypes;
            this.Chapters = chapters;
            this.Mountain = mountain;
            this.MHH_HeartID = mhhId;
            this.specialBerries = specialBerries;
            this.HeartTexture = heartTexture;
            this.ShowHeartWhen = showHeartWhen;
            this.PanelColor = panelColor;
            this.DeathIcon = deathIcon;
            this.ShowChapterWhen = showChapterWhen.ToLower();
            this.Large = large;
            this.StrawberryIcon = strawberryIcon;
        }

        private static string _chapterOptionRBHPos = "ReallyBigHelper_ChapterOptionRBHPos";

        public static RBHPos GetRBHPos(OuiChapterPanel.Option self) {
            return DynamicData.For(self).Get(_chapterOptionRBHPos) as RBHPos;
        }
        
        public List<RBHPos> GetDisplayedChapters(AreaKey area) {
            if (SaveData.Instance.DebugMode || SaveData.Instance.CheatMode) return this.Chapters;
            return this.Chapters.FindAll(chapter => chapter.shouldShow(area));
        }

        public OuiChapterPanel.Option StaleOption;
        public OuiChapterPanel.Option CreateOption(AreaKey area) {
            var toReturn = new OuiChapterPanel.Option() {
                // public string ID;
                Bg = this.TabTexture,
                BgColor = this.TabColor,
                Label = this.Label(area),
                Icon = this.Icon,
                CheckpointLevelName = (this.Chapters.Count == 0
                    ? AreaData.Get(area).Mode.TryGet((int)area.Mode)?.Checkpoints.TryGet(this.Id)?.Level ?? ""
                    : ""),
                CheckpointRotation = Calc.Random.Choose(-1, 1) * Calc.Random.Range(0.05f, 0.2f),
                CheckpointOffset = new Vector2(Calc.Random.Range(-16, 16), Calc.Random.Range(-16, 16)),
                Siblings = this.parent?.Chapters.FindAll(rbhPos=>rbhPos.shouldShow(area)).Count ?? 0,
                Large = this.Large,
            };
            this.StaleOption = toReturn;
            return AssignPosition(toReturn, this);
        }

        public string Label(AreaKey area) {
            if (this.DialogKey.StartsWith("/"))
                return Dialog.Clean(this.DialogKey.Substring(1));
            return Dialog.Clean($"ReallyBigHelper_{area.SID}_{this.DialogKey}");
        }

        public static OuiChapterPanel.Option AssignPosition(OuiChapterPanel.Option self, RBHPos position) {
            DynamicData.For(self).Add(_chapterOptionRBHPos, position);
            return self;
        }

        public bool shouldShow(AreaKey areaKey) {
            if (SaveData.Instance.DebugMode || SaveData.Instance.CheatMode) return true;
            
            var area = AreaData.Get(areaKey);
            if (Regex.IsMatch(this.ShowChapterWhen, @"a[-_ ]?(side)?[-_ ]?complete") &&
                !SaveData.Instance.Areas_Safe[areaKey.ID].Modes[0].Completed)
                return false;
            if (Regex.IsMatch(this.ShowChapterWhen, @"b[-_ ]?(side)?") && area.HasMode(AreaMode.BSide) &&
                !SaveData.Instance.Areas_Safe[areaKey.ID].Cassette)
                return false;
            if (Regex.IsMatch(this.ShowChapterWhen, @"b[-_ ]?(side)?[-_ ]?complete") &&
                SaveData.Instance.Areas_Safe[areaKey.ID].Modes.Length<2 && SaveData.Instance.Areas_Safe[areaKey.ID].Modes[1].Completed)
                return false;
            if (Regex.IsMatch(this.ShowChapterWhen, @"c[-_ ]?(side)?") && area.HasMode(AreaMode.CSide) &&
                SaveData.Instance.UnlockedModes < 3)
                return false;
            if (Regex.IsMatch(this.ShowChapterWhen, @"c[-_ ]?(side)?[-_ ]?complete") &&
                SaveData.Instance.Areas_Safe[areaKey.ID].Modes.Length<3 && SaveData.Instance.Areas_Safe[areaKey.ID].Modes[2].Completed)
                return false;
            
            return this.Id switch {
                -1 => this.Chapters.Any(child => child.shouldShow(areaKey)),
                0 => true,
                _ => SaveData.Instance.Areas_Safe[areaKey.ID].Modes[(int)areaKey.Mode].Checkpoints
                    .Contains(AreaData.Get(areaKey).Mode[(int)areaKey.Mode].Checkpoints.TryGet(this.Id-1)?.Level)
            };
        }

        public string StartLevel(AreaKey areaKey) {
            var areaData = AreaData.Get(areaKey).Mode[(int)areaKey.Mode];
            return this.Id == 0 ? null : areaData.Checkpoints[this.Id-1].Level;
        }

        public int Height{
            get => this.DisplayType switch {
                CheckpointMetadata.DisplayTypes.INFO => 540,
                CheckpointMetadata.DisplayTypes.PREVIEW => 730,
                _ => 300,
            };
        }

        public HashSet<int> allIds() {
            if (this.Id >= 0) {
                return new HashSet<int>{this.Id};
            }
        
            var toReturn = new HashSet<int>();
            foreach (var child in this.Chapters) {
                toReturn.UnionWith(child.allIds());
            }
        
            return toReturn;
        }

        public HashSet<SpecialBerryIdentifier> getSpecialBerries() {
            var toReturn = new HashSet<SpecialBerryIdentifier>();
            if(this.specialBerries != null) toReturn.UnionWith(this.specialBerries);

            foreach (var child in this.Chapters) {
                toReturn.UnionWith(child.getSpecialBerries());
            }

            return toReturn;
        }

        public override string ToString() {
            return this.ToString(0);
        }

        public string ToString(int depth) {
            var depthStr = new string(' ', depth * 2);
            var chaptersStr = "";
            foreach (var chapter in this.Chapters) chaptersStr += $"\n{chapter.ToString(depth + 1)}";

            return
                $"{depthStr}---\n{depthStr}tabColor={this.TabColor.ToString()}\n{depthStr}iconColor={this.IconColor.ToString()
                }\n{depthStr}icon={this.Icon.AtlasPath}\n{depthStr}tab={this.TabTexture.AtlasPath}\n{depthStr}id=${this.Id
                }\n{depthStr}text={this.DialogKey}\n{depthStr}Chapters:{chaptersStr}";
        }
    }
}
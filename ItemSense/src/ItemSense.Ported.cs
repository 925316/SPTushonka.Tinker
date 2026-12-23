using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using System.Security;
using System.Security.Permissions;
using ItemSense.Components;
using ItemSense.Enums;
using ItemSense.Helpers;
using ItemSense.Models;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Comfort.Common;
using CommonAssets.Scripts.Game;
using EFT;
using EFT.Interactive;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Injection;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Object = UnityEngine.Object;
using JsonType;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;


internal sealed class ConfigurationManagerAttributes
{
	public bool? ShowRangeAsPercent;

	public Action<ConfigEntryBase> CustomDrawer;

	public bool? Browsable;

	public string Category;

	public object DefaultValue;

	public bool? HideDefaultButton;

	public bool? HideSettingName;

	public string Description;

	public string DispName;

	public int? Order;

	public bool? ReadOnly;

	public bool? IsAdvanced;

	public Func<object, string> ObjToStr;

	public Func<string, object> StrToObj;
}
namespace BepInEx.Configuration
{
	public readonly struct KeyboardShortcut
	{
		public KeyCode MainKey
		{
			[CompilerGenerated]
			get
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				return field;
			}
		}

		public KeyCode[] Modifiers { get; }

		public KeyboardShortcut(KeyCode mainKey, params KeyCode[] modifiers)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			MainKey = mainKey;
			Modifiers = modifiers ?? Array.Empty<KeyCode>();
		}

		public static void RegisterTomlConverter()
		{
			//IL_001b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0020: Unknown result type (might be due to invalid IL or missing references)
			//IL_008b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0090: Unknown result type (might be due to invalid IL or missing references)
			//IL_0045: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
			//IL_006f: Expected Obj, but got Unknown
			//IL_00df: Expected Obj, but got Unknown
			if (!TomlTypeConverter.CanConvert(typeof(KeyboardShortcut)))
			{
				TomlTypeConverter.AddConverter(typeof(KeyboardShortcut), new TypeConverter
				{
					ConvertToString = (object value, Type _) => ((KeyboardShortcut)value/*cast due to constrained. prefix*/).ToString(),
					ConvertToObject = (string value, Type _) => Parse(value)
				});
			}
			if (!TomlTypeConverter.CanConvert(typeof(Color)))
			{
				TomlTypeConverter.AddConverter(typeof(Color), new TypeConverter
				{
					ConvertToString = (object value, Type _) =>
					{
						//IL_0001: Unknown result type (might be due to invalid IL or missing references)
						//IL_0006: Unknown result type (might be due to invalid IL or missing references)
						Color val = (Color)value;
						return string.Join(",", new string[4]
						{
							val.r.ToString(CultureInfo.InvariantCulture),
							val.g.ToString(CultureInfo.InvariantCulture),
							val.b.ToString(CultureInfo.InvariantCulture),
							val.a.ToString(CultureInfo.InvariantCulture)
						});
					},
					ConvertToObject = (string value, Type _) =>
					{
						//IL_0001: Unknown result type (might be due to invalid IL or missing references)
						return ParseColor(value);
					}
				});
			}
		}

		private static Color ParseColor(string value)
		{
			//IL_0069: Unknown result type (might be due to invalid IL or missing references)
			//IL_0096: Unknown result type (might be due to invalid IL or missing references)
			string[] array = (value ?? string.Empty).Split(new char[2] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
			if (array.Length < 3 || !float.TryParse(array[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || !float.TryParse(array[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) || !float.TryParse(array[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var result3))
			{
				return Color.white;
			}
			float result4 = 1f;
			if (array.Length > 3)
			{
				float.TryParse(array[3], NumberStyles.Float, CultureInfo.InvariantCulture, out result4);
			}
			return new Color(result, result2, result3, result4);
		}

		public static KeyboardShortcut Parse(string value)
		{
			//IL_004e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0070: Unknown result type (might be due to invalid IL or missing references)
			string[] array = (value ?? string.Empty).Split(new char[2] { '+', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
			if (array.Length == 0)
			{
				return new KeyboardShortcut((KeyCode)0);
			}
			List<KeyCode> list = new List<KeyCode>(array.Length);
			string[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				if (Enum.TryParse<KeyCode>(array2[i], true, out KeyCode result))
				{
					list.Add(result);
				}
			}
			if (list.Count != 0)
			{
				return new KeyboardShortcut(list[list.Count - 1], list.Take(list.Count - 1).ToArray());
			}
			return new KeyboardShortcut((KeyCode)0);
		}

		public override string ToString()
		{
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			return string.Join(" + ", from key in Modifiers.Append(MainKey)
				select ((object)key/*cast due to constrained. prefix*/).ToString());
		}
	}
}
namespace ItemSense
{
	[BepInPlugin("com.spt.itemsense", "ItemSense", "0.1.0")]
	public sealed class SensePlugin : BasePlugin
	{
		public const string PluginGuid = "com.spt.itemsense";

		public const string PluginName = "ItemSense";

		public const string PluginVersion = "0.1.0";

		private static ManualLogSource _log;

		private Harmony _harmony;

		public static SensePlugin Instance { get; private set; }

		public static ManualLogSource Log => _log;

		public override void Load()
		{
			//IL_0072: Unknown result type (might be due to invalid IL or missing references)
			//IL_007c: Expected Obj, but got Unknown
			//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ab: Expected Obj, but got Unknown
			Instance = this;
			_log = ((BasePlugin)this).Log;
			Log.LogInfo((object)"[startup] registering configuration converters");
			KeyboardShortcut.RegisterTomlConverter();
			Log.LogInfo((object)"[startup] binding configuration");
			Settings.Init(((BasePlugin)this).Config, "0.1.0");
			_harmony = new Harmony("com.spt.itemsense");
			_harmony.PatchAll(typeof(SensePlugin).Assembly);
			SenseDriver.Install();
			ManualLogSource log = Log;
			bool flag = default;
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(30, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>("ItemSense");
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>("0.1.0");
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" loaded (Harmony, no Inutil).");
			}
			log.LogInfo(val);
		}

		public override bool Unload()
		{
			//IL_0022: Unknown result type (might be due to invalid IL or missing references)
			//IL_0028: Expected Obj, but got Unknown
			try
			{
				Harmony harmony = _harmony;
				if (harmony != null)
				{
					harmony.UnpatchSelf();
				}
			}
			catch (Exception ex)
			{
				ManualLogSource log = Log;
				if (log != null)
				{
					bool flag = default;
					BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(18, 1, out flag);
					if (flag)
					{
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("[unload] harmony: ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
					}
					log.LogWarning(val);
				}
			}
			Instance = null;
			_log = null;
			return true;
		}
	}
}
namespace ItemSense.Models
{
	public struct SenseDeadPlayer(Player Victim, Player Aggressor)
	{
		public Player victim = Victim;

		public Player aggressor = Aggressor;
	}
}
namespace ItemSense.Patches
{
	[HarmonyPatch(typeof(GameWorld), "OnGameStarted")]
	internal static class GameStartedPatch
	{
		[HarmonyPostfix]
		private static void Postfix()
		{
			SenseController.OnRaidStarted();
		}
	}
	[HarmonyPatch(typeof(Player), "OnDead")]
	internal static class PlayerOnDeadPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			SenseController.RecordDeath(__instance);
		}
	}
	[HarmonyPatch(typeof(LocalPlayer), "OnDead")]
	internal static class LocalPlayerOnDeadPatch
	{
		[HarmonyPostfix]
		private static void Postfix(LocalPlayer __instance)
		{
			SenseController.RecordDeath((Player)(object)__instance);
		}
	}
	[HarmonyPatch(typeof(PrismEffects), "OnEnable")]
	internal static class PrismEffectsPatch
	{
		[HarmonyPostfix]
		private static void Postfix(PrismEffects __instance)
		{
			SenseController.CapturePrismEffects(__instance);
		}
	}
}
namespace ItemSense.Helpers
{
	internal static class GameUtils
	{
		internal static bool IsScavRaid(Player player)
		{
			//IL_000a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0010: Invalid comparison between Unknown and I4
			if ((Object)(object)player != (Object)null)
			{
				return (int)player.Side == 4;
			}
			return false;
		}
	}

	internal static class Il2CppCollections
	{
		public static List<T> ToManaged<T>(this IEnumerable<T> source) where T : Il2CppObjectBase
		{
			List<T> list = new List<T>();
			if (source == null || ((Il2CppObjectBase)source).Pointer == IntPtr.Zero)
			{
				return list;
			}
			foreach (T item in source)
			{
				if (item != null)
				{
					list.Add(item);
				}
			}
			return list;
		}

		public static List<Item> AllItems(Item root, bool includeParent = true)
		{
			List<Item> list = new List<Item>();
			if (root == null)
			{
				return list;
			}
			Il2CppSystem.Collections.Generic.List<Item> val = new Il2CppSystem.Collections.Generic.List<Item>();
			ItemExtensions.GetAllItemsNonAlloc<Item>(root, val, false, includeParent);
			for (int i = 0; i < val.Count; i++)
			{
				Item val2 = val[i];
				if (val2 != null)
				{
					list.Add(val2);
				}
			}
			return list;
		}

		public static List<Item> PlayerRaidItems(Inventory inventory)
		{
			List<Item> list = new List<Item>();
			if (inventory == null)
			{
				return list;
			}
			Il2CppSystem.Collections.Generic.List<Item> val = new Il2CppSystem.Collections.Generic.List<Item>();
			inventory.GetPlayerItemsNonAlloc(val, (EPlayerItems)6);
			for (int i = 0; i < val.Count; i++)
			{
				Item val2 = val[i];
				if (val2 != null)
				{
					list.Add(val2);
				}
			}
			return list;
		}
	}
	public static class SenseHelper
	{
		public static string Localized(string id, EStringCase @case)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return LocalizationExtensions.Localized(id, @case);
		}

		public static string ItemName(Item item)
		{
			if (item == null)
			{
				return string.Empty;
			}
			try
			{
				string text = LocalizationExtensions.LocalizedName(item);
				if (!string.IsNullOrEmpty(text))
				{
					return text;
				}
			}
			catch
			{
			}
			return Localized(item.Name, (EStringCase)0);
		}

		public static string ItemShortName(Item item)
		{
			if (item == null)
			{
				return string.Empty;
			}
			return Localized(item.ShortName, (EStringCase)0);
		}

		public static string Transliterate(string text)
		{
			return Transliteration.Transliterate(text);
		}

		public static Color ToColor(TaxonomyColor taxonomyColor)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return TaxonomyColorExtension.ToColor(taxonomyColor);
		}

		public static bool IsNightVisionActive(Player player)
		{
			NightVisionComponent val = ((player == null) ? null : player.NightVisionObserver?.Component);
			if (val != null)
			{
				return val.Togglable.On;
			}
			return false;
		}

		public static void SetTextOutline(TextMeshPro textMeshPro, float outlineWidth, Color outlineColor)
		{
			//IL_0022: Unknown result type (might be due to invalid IL or missing references)
			Material fontMaterial = ((TMP_Text)textMeshPro).fontMaterial;
			fontMaterial.EnableKeyword("OUTLINE_ON");
			fontMaterial.SetFloat("_OutlineWidth", outlineWidth);
			fontMaterial.SetColor("_OutlineColor", outlineColor);
			((TMP_Text)textMeshPro).UpdateMeshPadding();
		}
	}
	internal class Settings
	{
		private static string senseSectionTitle = "ItemSense";

		private static string effectsSectionTitle = "ItemSense Effects";

		private static string colorsSectionTitle = "Colors";

		public static ConfigEntry<EnableSense> Enabled { get; set; }

		public static ConfigEntry<bool> EnableExfilSense { get; set; }

		public static ConfigEntry<bool> SenseAlwaysOn { get; set; }

		public static ConfigEntry<bool> EnableContainers { get; set; }

		public static ConfigEntry<bool> EnableBodies { get; set; }

		public static ConfigEntry<bool> EnableLooseLoot { get; set; }

		public static ConfigEntry<KeyboardShortcut> SenseKey { get; set; }

		public static ConfigEntry<bool> DoubleClick { get; set; }

		public static ConfigEntry<float> Cooldown { get; set; }

		public static ConfigEntry<float> Duration { get; set; }

		public static ConfigEntry<float> ExfilDuration { get; set; }

		public static ConfigEntry<int> Radius { get; set; }

		public static ConfigEntry<int> DeadPlayerRadius { get; set; }

		public static ConfigEntry<float> Speed { get; set; }

		public static ConfigEntry<float> MaxHeight { get; set; }

		public static ConfigEntry<float> MinHeight { get; set; }

		public static ConfigEntry<bool> ContainerLootcount { get; set; }

		public static ConfigEntry<bool> EnableFlea { get; set; }

		public static ConfigEntry<bool> FleaIncludeAmmo { get; set; }

		public static ConfigEntry<bool> UseBackgroundColor { get; set; }

		public static ConfigEntry<float> Size { get; set; }

		public static ConfigEntry<float> SizeClamp { get; set; }

		public static ConfigEntry<float> VerticalOffset { get; set; }

		public static ConfigEntry<float> TextOffset { get; set; }

		public static ConfigEntry<float> ExfilVerticalOffset { get; set; }

		public static ConfigEntry<float> IntensitySpeed { get; set; }

		public static ConfigEntry<float> AlwaysOnFrequency { get; set; }

		public static ConfigEntry<float> LightIntensity { get; set; }

		public static ConfigEntry<float> LightRange { get; set; }

		public static ConfigEntry<bool> LightShadows { get; set; }

		public static ConfigEntry<float> ExfilLightIntensity { get; set; }

		public static ConfigEntry<float> ExfilLightRange { get; set; }

		public static ConfigEntry<bool> ExfilLightShadows { get; set; }

		public static ConfigEntry<bool> useDof { get; set; }

		public static ConfigEntry<Color> ExfilColor { get; set; }

		public static ConfigEntry<Color> ExfilUnmetColor { get; set; }

		public static ConfigEntry<Color> TextColor { get; set; }

		public static ConfigEntry<Color> WishListItemsColor { get; set; }

		public static ConfigEntry<Color> NonFleaItemsColor { get; set; }

		public static ConfigEntry<Color> LootableContainerColor { get; set; }

		public static ConfigEntry<Color> ObservedLootItemColor { get; set; }

		public static ConfigEntry<Color> OthersColor { get; set; }

		public static ConfigEntry<Color> BuildingMaterialsColor { get; set; }

		public static ConfigEntry<Color> ElectronicsColor { get; set; }

		public static ConfigEntry<Color> EnergyElementsColor { get; set; }

		public static ConfigEntry<Color> FlammableMaterialsColor { get; set; }

		public static ConfigEntry<Color> HouseholdMaterialsColor { get; set; }

		public static ConfigEntry<Color> MedicalSuppliesColor { get; set; }

		public static ConfigEntry<Color> ToolsColor { get; set; }

		public static ConfigEntry<Color> ValuablesColor { get; set; }

		public static ConfigEntry<Color> BackpacksColor { get; set; }

		public static ConfigEntry<Color> BodyArmorColor { get; set; }

		public static ConfigEntry<Color> EyewearColor { get; set; }

		public static ConfigEntry<Color> FacecoversColor { get; set; }

		public static ConfigEntry<Color> GearComponentsColor { get; set; }

		public static ConfigEntry<Color> HeadgearColor { get; set; }

		public static ConfigEntry<Color> HeadsetsColor { get; set; }

		public static ConfigEntry<Color> SecureContainersColor { get; set; }

		public static ConfigEntry<Color> StorageContainersColor { get; set; }

		public static ConfigEntry<Color> TacticalRigsColor { get; set; }

		public static ConfigEntry<Color> FunctionalModsColor { get; set; }

		public static ConfigEntry<Color> GearModsColor { get; set; }

		public static ConfigEntry<Color> VitalPartsColor { get; set; }

		public static ConfigEntry<Color> AssaultCarbinesColor { get; set; }

		public static ConfigEntry<Color> AssaultRiflesColor { get; set; }

		public static ConfigEntry<Color> BoltActionRiflesColor { get; set; }

		public static ConfigEntry<Color> GrenadeLaunchersColor { get; set; }

		public static ConfigEntry<Color> MachineGunsColor { get; set; }

		public static ConfigEntry<Color> MarksmanRiflesColor { get; set; }

		public static ConfigEntry<Color> PistolsColor { get; set; }

		public static ConfigEntry<Color> SMGsColor { get; set; }

		public static ConfigEntry<Color> ShotgunsColor { get; set; }

		public static ConfigEntry<Color> SpecialWeaponsColor { get; set; }

		public static ConfigEntry<Color> MeleeWeaponsColor { get; set; }

		public static ConfigEntry<Color> ThrowablesColor { get; set; }

		public static ConfigEntry<Color> AmmoPacksColor { get; set; }

		public static ConfigEntry<Color> RoundsColor { get; set; }

		public static ConfigEntry<Color> DrinksColor { get; set; }

		public static ConfigEntry<Color> FoodColor { get; set; }

		public static ConfigEntry<Color> InjectorsColor { get; set; }

		public static ConfigEntry<Color> InjuryTreatmentColor { get; set; }

		public static ConfigEntry<Color> MedkitsColor { get; set; }

		public static ConfigEntry<Color> PillsColor { get; set; }

		public static ConfigEntry<Color> ElectronicKeysColor { get; set; }

		public static ConfigEntry<Color> MechanicalKeysColor { get; set; }

		public static ConfigEntry<Color> InfoItemsColor { get; set; }

		public static ConfigEntry<Color> QuestItemsColor { get; set; }

		public static ConfigEntry<Color> SpecialEquipmentColor { get; set; }

		public static ConfigEntry<Color> MapsColor { get; set; }

		public static ConfigEntry<Color> MoneyColor { get; set; }

		public static ConfigEntry<string> Version { get; set; }

		public static void Init(ConfigFile Config, string version)
		{
			//IL_0048: Unknown result type (might be due to invalid IL or missing references)
			//IL_0052: Expected Obj, but got Unknown
			//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d7: Expected Obj, but got Unknown
			//IL_010c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0116: Expected Obj, but got Unknown
			//IL_014b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0155: Expected Obj, but got Unknown
			//IL_018a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0194: Expected Obj, but got Unknown
			//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
			//IL_01d3: Expected Obj, but got Unknown
			//IL_0208: Unknown result type (might be due to invalid IL or missing references)
			//IL_0212: Expected Obj, but got Unknown
			//IL_0252: Unknown result type (might be due to invalid IL or missing references)
			//IL_025c: Expected Obj, but got Unknown
			//IL_029d: Unknown result type (might be due to invalid IL or missing references)
			//IL_02a7: Expected Obj, but got Unknown
			//IL_02ec: Unknown result type (might be due to invalid IL or missing references)
			//IL_02f6: Expected Obj, but got Unknown
			//IL_032f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0339: Expected Obj, but got Unknown
			//IL_0372: Unknown result type (might be due to invalid IL or missing references)
			//IL_037c: Expected Obj, but got Unknown
			//IL_03b2: Unknown result type (might be due to invalid IL or missing references)
			//IL_03bc: Expected Obj, but got Unknown
			//IL_03f2: Unknown result type (might be due to invalid IL or missing references)
			//IL_03fc: Expected Obj, but got Unknown
			//IL_0435: Unknown result type (might be due to invalid IL or missing references)
			//IL_043f: Expected Obj, but got Unknown
			//IL_0484: Unknown result type (might be due to invalid IL or missing references)
			//IL_048e: Expected Obj, but got Unknown
			//IL_04d3: Unknown result type (might be due to invalid IL or missing references)
			//IL_04dd: Expected Obj, but got Unknown
			//IL_051e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0528: Expected Obj, but got Unknown
			//IL_055d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0567: Expected Obj, but got Unknown
			//IL_059c: Unknown result type (might be due to invalid IL or missing references)
			//IL_05a6: Expected Obj, but got Unknown
			//IL_05db: Unknown result type (might be due to invalid IL or missing references)
			//IL_05e5: Expected Obj, but got Unknown
			//IL_061e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0628: Expected Obj, but got Unknown
			//IL_0661: Unknown result type (might be due to invalid IL or missing references)
			//IL_066b: Expected Obj, but got Unknown
			//IL_06b0: Unknown result type (might be due to invalid IL or missing references)
			//IL_06ba: Expected Obj, but got Unknown
			//IL_06ff: Unknown result type (might be due to invalid IL or missing references)
			//IL_0709: Expected Obj, but got Unknown
			//IL_074e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0758: Expected Obj, but got Unknown
			//IL_079d: Unknown result type (might be due to invalid IL or missing references)
			//IL_07a7: Expected Obj, but got Unknown
			//IL_07ec: Unknown result type (might be due to invalid IL or missing references)
			//IL_07f6: Expected Obj, but got Unknown
			//IL_083b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0845: Expected Obj, but got Unknown
			//IL_087e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0888: Expected Obj, but got Unknown
			//IL_08c1: Unknown result type (might be due to invalid IL or missing references)
			//IL_08cb: Expected Obj, but got Unknown
			//IL_090c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0916: Expected Obj, but got Unknown
			//IL_094f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0959: Expected Obj, but got Unknown
			//IL_0992: Unknown result type (might be due to invalid IL or missing references)
			//IL_099c: Expected Obj, but got Unknown
			//IL_09d1: Unknown result type (might be due to invalid IL or missing references)
			//IL_09db: Expected Obj, but got Unknown
			//IL_0a20: Unknown result type (might be due to invalid IL or missing references)
			//IL_0a2a: Expected Obj, but got Unknown
			//IL_0a69: Unknown result type (might be due to invalid IL or missing references)
			//IL_0a73: Expected Obj, but got Unknown
			//IL_0aa9: Unknown result type (might be due to invalid IL or missing references)
			//IL_0ab3: Expected Obj, but got Unknown
			//IL_0ae9: Unknown result type (might be due to invalid IL or missing references)
			//IL_0af3: Expected Obj, but got Unknown
			//IL_0b29: Unknown result type (might be due to invalid IL or missing references)
			//IL_0b33: Expected Obj, but got Unknown
			//IL_0b65: Unknown result type (might be due to invalid IL or missing references)
			//IL_0b6f: Expected Obj, but got Unknown
			//IL_0ba1: Unknown result type (might be due to invalid IL or missing references)
			//IL_0bab: Expected Obj, but got Unknown
			//IL_0bcf: Unknown result type (might be due to invalid IL or missing references)
			//IL_0bf8: Unknown result type (might be due to invalid IL or missing references)
			//IL_0c02: Expected Obj, but got Unknown
			//IL_0c26: Unknown result type (might be due to invalid IL or missing references)
			//IL_0c4f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0c59: Expected Obj, but got Unknown
			//IL_0c7d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0ca6: Unknown result type (might be due to invalid IL or missing references)
			//IL_0cb0: Expected Obj, but got Unknown
			//IL_0cd4: Unknown result type (might be due to invalid IL or missing references)
			//IL_0cfd: Unknown result type (might be due to invalid IL or missing references)
			//IL_0d07: Expected Obj, but got Unknown
			//IL_0d2b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0d54: Unknown result type (might be due to invalid IL or missing references)
			//IL_0d5e: Expected Obj, but got Unknown
			//IL_0d82: Unknown result type (might be due to invalid IL or missing references)
			//IL_0dab: Unknown result type (might be due to invalid IL or missing references)
			//IL_0db5: Expected Obj, but got Unknown
			//IL_0dd9: Unknown result type (might be due to invalid IL or missing references)
			//IL_0e02: Unknown result type (might be due to invalid IL or missing references)
			//IL_0e0c: Expected Obj, but got Unknown
			//IL_0e30: Unknown result type (might be due to invalid IL or missing references)
			//IL_0e59: Unknown result type (might be due to invalid IL or missing references)
			//IL_0e63: Expected Obj, but got Unknown
			//IL_0e87: Unknown result type (might be due to invalid IL or missing references)
			//IL_0eb0: Unknown result type (might be due to invalid IL or missing references)
			//IL_0eba: Expected Obj, but got Unknown
			//IL_0ede: Unknown result type (might be due to invalid IL or missing references)
			//IL_0f07: Unknown result type (might be due to invalid IL or missing references)
			//IL_0f11: Expected Obj, but got Unknown
			//IL_0f35: Unknown result type (might be due to invalid IL or missing references)
			//IL_0f5e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0f68: Expected Obj, but got Unknown
			//IL_0f8c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0fb5: Unknown result type (might be due to invalid IL or missing references)
			//IL_0fbf: Expected Obj, but got Unknown
			//IL_0fe3: Unknown result type (might be due to invalid IL or missing references)
			//IL_100c: Unknown result type (might be due to invalid IL or missing references)
			//IL_1016: Expected Obj, but got Unknown
			//IL_103a: Unknown result type (might be due to invalid IL or missing references)
			//IL_1063: Unknown result type (might be due to invalid IL or missing references)
			//IL_106d: Expected Obj, but got Unknown
			//IL_1091: Unknown result type (might be due to invalid IL or missing references)
			//IL_10ba: Unknown result type (might be due to invalid IL or missing references)
			//IL_10c4: Expected Obj, but got Unknown
			//IL_10e8: Unknown result type (might be due to invalid IL or missing references)
			//IL_1111: Unknown result type (might be due to invalid IL or missing references)
			//IL_111b: Expected Obj, but got Unknown
			//IL_113f: Unknown result type (might be due to invalid IL or missing references)
			//IL_1168: Unknown result type (might be due to invalid IL or missing references)
			//IL_1172: Expected Obj, but got Unknown
			//IL_1196: Unknown result type (might be due to invalid IL or missing references)
			//IL_11bf: Unknown result type (might be due to invalid IL or missing references)
			//IL_11c9: Expected Obj, but got Unknown
			//IL_11ed: Unknown result type (might be due to invalid IL or missing references)
			//IL_1216: Unknown result type (might be due to invalid IL or missing references)
			//IL_1220: Expected Obj, but got Unknown
			//IL_1244: Unknown result type (might be due to invalid IL or missing references)
			//IL_126d: Unknown result type (might be due to invalid IL or missing references)
			//IL_1277: Expected Obj, but got Unknown
			//IL_129b: Unknown result type (might be due to invalid IL or missing references)
			//IL_12c4: Unknown result type (might be due to invalid IL or missing references)
			//IL_12ce: Expected Obj, but got Unknown
			//IL_12f2: Unknown result type (might be due to invalid IL or missing references)
			//IL_131b: Unknown result type (might be due to invalid IL or missing references)
			//IL_1325: Expected Obj, but got Unknown
			//IL_1349: Unknown result type (might be due to invalid IL or missing references)
			//IL_1372: Unknown result type (might be due to invalid IL or missing references)
			//IL_137c: Expected Obj, but got Unknown
			//IL_13a0: Unknown result type (might be due to invalid IL or missing references)
			//IL_13c9: Unknown result type (might be due to invalid IL or missing references)
			//IL_13d3: Expected Obj, but got Unknown
			//IL_13f7: Unknown result type (might be due to invalid IL or missing references)
			//IL_1420: Unknown result type (might be due to invalid IL or missing references)
			//IL_142a: Expected Obj, but got Unknown
			//IL_144e: Unknown result type (might be due to invalid IL or missing references)
			//IL_1477: Unknown result type (might be due to invalid IL or missing references)
			//IL_1481: Expected Obj, but got Unknown
			//IL_14a5: Unknown result type (might be due to invalid IL or missing references)
			//IL_14ce: Unknown result type (might be due to invalid IL or missing references)
			//IL_14d8: Expected Obj, but got Unknown
			//IL_14fc: Unknown result type (might be due to invalid IL or missing references)
			//IL_1525: Unknown result type (might be due to invalid IL or missing references)
			//IL_152f: Expected Obj, but got Unknown
			//IL_1553: Unknown result type (might be due to invalid IL or missing references)
			//IL_157c: Unknown result type (might be due to invalid IL or missing references)
			//IL_1586: Expected Obj, but got Unknown
			//IL_15aa: Unknown result type (might be due to invalid IL or missing references)
			//IL_15d3: Unknown result type (might be due to invalid IL or missing references)
			//IL_15dd: Expected Obj, but got Unknown
			//IL_1601: Unknown result type (might be due to invalid IL or missing references)
			//IL_162a: Unknown result type (might be due to invalid IL or missing references)
			//IL_1634: Expected Obj, but got Unknown
			//IL_1658: Unknown result type (might be due to invalid IL or missing references)
			//IL_1681: Unknown result type (might be due to invalid IL or missing references)
			//IL_168b: Expected Obj, but got Unknown
			//IL_16af: Unknown result type (might be due to invalid IL or missing references)
			//IL_16d8: Unknown result type (might be due to invalid IL or missing references)
			//IL_16e2: Expected Obj, but got Unknown
			//IL_1706: Unknown result type (might be due to invalid IL or missing references)
			//IL_172f: Unknown result type (might be due to invalid IL or missing references)
			//IL_1739: Expected Obj, but got Unknown
			//IL_175d: Unknown result type (might be due to invalid IL or missing references)
			//IL_1786: Unknown result type (might be due to invalid IL or missing references)
			//IL_1790: Expected Obj, but got Unknown
			//IL_17b4: Unknown result type (might be due to invalid IL or missing references)
			//IL_17dd: Unknown result type (might be due to invalid IL or missing references)
			//IL_17e7: Expected Obj, but got Unknown
			//IL_180b: Unknown result type (might be due to invalid IL or missing references)
			//IL_1834: Unknown result type (might be due to invalid IL or missing references)
			//IL_183e: Expected Obj, but got Unknown
			//IL_1862: Unknown result type (might be due to invalid IL or missing references)
			//IL_188b: Unknown result type (might be due to invalid IL or missing references)
			//IL_1895: Expected Obj, but got Unknown
			//IL_18b9: Unknown result type (might be due to invalid IL or missing references)
			//IL_18e2: Unknown result type (might be due to invalid IL or missing references)
			//IL_18ec: Expected Obj, but got Unknown
			//IL_1910: Unknown result type (might be due to invalid IL or missing references)
			//IL_1939: Unknown result type (might be due to invalid IL or missing references)
			//IL_1943: Expected Obj, but got Unknown
			//IL_1967: Unknown result type (might be due to invalid IL or missing references)
			//IL_1990: Unknown result type (might be due to invalid IL or missing references)
			//IL_199a: Expected Obj, but got Unknown
			//IL_19be: Unknown result type (might be due to invalid IL or missing references)
			//IL_19e7: Unknown result type (might be due to invalid IL or missing references)
			//IL_19f1: Expected Obj, but got Unknown
			//IL_1a15: Unknown result type (might be due to invalid IL or missing references)
			//IL_1a3e: Unknown result type (might be due to invalid IL or missing references)
			//IL_1a48: Expected Obj, but got Unknown
			//IL_1a6c: Unknown result type (might be due to invalid IL or missing references)
			//IL_1a95: Unknown result type (might be due to invalid IL or missing references)
			//IL_1a9f: Expected Obj, but got Unknown
			//IL_1ac3: Unknown result type (might be due to invalid IL or missing references)
			//IL_1aec: Unknown result type (might be due to invalid IL or missing references)
			//IL_1af6: Expected Obj, but got Unknown
			//IL_1b1a: Unknown result type (might be due to invalid IL or missing references)
			//IL_1b40: Unknown result type (might be due to invalid IL or missing references)
			//IL_1b4a: Expected Obj, but got Unknown
			//IL_1b6e: Unknown result type (might be due to invalid IL or missing references)
			//IL_1b94: Unknown result type (might be due to invalid IL or missing references)
			//IL_1b9e: Expected Obj, but got Unknown
			//IL_1bc2: Unknown result type (might be due to invalid IL or missing references)
			//IL_1be8: Unknown result type (might be due to invalid IL or missing references)
			//IL_1bf2: Expected Obj, but got Unknown
			//IL_1c16: Unknown result type (might be due to invalid IL or missing references)
			//IL_1c3c: Unknown result type (might be due to invalid IL or missing references)
			//IL_1c46: Expected Obj, but got Unknown
			//IL_1c6a: Unknown result type (might be due to invalid IL or missing references)
			//IL_1c90: Unknown result type (might be due to invalid IL or missing references)
			//IL_1c9a: Expected Obj, but got Unknown
			//IL_1cbe: Unknown result type (might be due to invalid IL or missing references)
			//IL_1ce4: Unknown result type (might be due to invalid IL or missing references)
			//IL_1cee: Expected Obj, but got Unknown
			//IL_1d12: Unknown result type (might be due to invalid IL or missing references)
			//IL_1d38: Unknown result type (might be due to invalid IL or missing references)
			//IL_1d42: Expected Obj, but got Unknown
			//IL_1d66: Unknown result type (might be due to invalid IL or missing references)
			//IL_1d8c: Unknown result type (might be due to invalid IL or missing references)
			//IL_1d96: Expected Obj, but got Unknown
			//IL_1dba: Unknown result type (might be due to invalid IL or missing references)
			//IL_1de0: Unknown result type (might be due to invalid IL or missing references)
			//IL_1dea: Expected Obj, but got Unknown
			//IL_1e0e: Unknown result type (might be due to invalid IL or missing references)
			//IL_1e34: Unknown result type (might be due to invalid IL or missing references)
			//IL_1e3e: Expected Obj, but got Unknown
			//IL_1e62: Unknown result type (might be due to invalid IL or missing references)
			//IL_1e88: Unknown result type (might be due to invalid IL or missing references)
			//IL_1e92: Expected Obj, but got Unknown
			//IL_1eb6: Unknown result type (might be due to invalid IL or missing references)
			//IL_1edc: Unknown result type (might be due to invalid IL or missing references)
			//IL_1ee6: Expected Obj, but got Unknown
			//IL_1f0a: Unknown result type (might be due to invalid IL or missing references)
			//IL_1f30: Unknown result type (might be due to invalid IL or missing references)
			//IL_1f3a: Expected Obj, but got Unknown
			Version = Config.Bind<string>("Versioning", "Version", "0.0.0", new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 1,
					ReadOnly = true,
					IsAdvanced = true
				}
			}));
			bool flag = false;
			if (Version.Value == "0.0.0")
			{
				Version.Value = version;
				flag = true;
			}
			else if (Version.Value != version)
			{
				Version.Value = version;
				flag = true;
			}
			Enabled = Config.Bind<EnableSense>(senseSectionTitle, "EnableSense", EnableSense.OnText, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 380
				}
			}));
			EnableExfilSense = Config.Bind<bool>(senseSectionTitle, "EnableExfilSense", true, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 370
				}
			}));
			SenseAlwaysOn = Config.Bind<bool>(senseSectionTitle, "AlwaysOn", false, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 360
				}
			}));
			EnableContainers = Config.Bind<bool>(senseSectionTitle, "EnableContainers", true, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 355
				}
			}));
			EnableBodies = Config.Bind<bool>(senseSectionTitle, "EnableBodies", true, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 355
				}
			}));
			EnableLooseLoot = Config.Bind<bool>(senseSectionTitle, "EnableLooseLoot", true, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 355
				}
			}));
			SenseKey = Config.Bind<KeyboardShortcut>(senseSectionTitle, "SenseKey", new KeyboardShortcut((KeyCode)102), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 350
				}
			}));
			DoubleClick = Config.Bind<bool>(senseSectionTitle, "DoubleClick", true, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 340,
					IsAdvanced = true
				}
			}));
			Cooldown = Config.Bind<float>(senseSectionTitle, "Cooldown", 2f, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 330,
					IsAdvanced = true
				}
			}));
			Duration = Config.Bind<float>(senseSectionTitle, "Duration", 10f, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 320
				}
			}));
			ExfilDuration = Config.Bind<float>(senseSectionTitle, "Exfil Duration", 30f, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 320
				}
			}));
			Radius = Config.Bind<int>(senseSectionTitle, "Radius", 10, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 310
				}
			}));
			DeadPlayerRadius = Config.Bind<int>(senseSectionTitle, "DeadPlayerRadius", 20, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 310
				}
			}));
			Speed = Config.Bind<float>(senseSectionTitle, "Speed", 20f, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 300
				}
			}));
			MaxHeight = Config.Bind<float>(senseSectionTitle, "MaxHeight", 10f, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 290,
					IsAdvanced = true
				}
			}));
			MinHeight = Config.Bind<float>(senseSectionTitle, "MinHeight", -10f, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 280,
					IsAdvanced = true
				}
			}));
			ContainerLootcount = Config.Bind<bool>(senseSectionTitle, "ContainerLootcount", true, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 272,
					IsAdvanced = true
				}
			}));
			EnableFlea = Config.Bind<bool>(senseSectionTitle, "Enable Flea", true, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 270
				}
			}));
			FleaIncludeAmmo = Config.Bind<bool>(senseSectionTitle, "Flea Include Ammo", false, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 260
				}
			}));
			UseBackgroundColor = Config.Bind<bool>(senseSectionTitle, "Use Background Color", false, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 255
				}
			}));
			Size = Config.Bind<float>(senseSectionTitle, "Size", 0.5f, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 250
				}
			}));
			SizeClamp = Config.Bind<float>(senseSectionTitle, "Size Clamp", 3f, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 230,
					IsAdvanced = true
				}
			}));
			VerticalOffset = Config.Bind<float>(senseSectionTitle, "Vertical Offset", 0.22f, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 220,
					IsAdvanced = true
				}
			}));
			TextOffset = Config.Bind<float>(senseSectionTitle, "Text Offset", 0.15f, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 217,
					IsAdvanced = true
				}
			}));
			ExfilVerticalOffset = Config.Bind<float>(senseSectionTitle, "ExfilVertical Offset", 40f, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 215,
					IsAdvanced = true
				}
			}));
			IntensitySpeed = Config.Bind<float>(senseSectionTitle, "Intensity Speed", 2f, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 210,
					IsAdvanced = true
				}
			}));
			AlwaysOnFrequency = Config.Bind<float>(senseSectionTitle, "AlwaysOn Frequency", 2f, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 200,
					IsAdvanced = true
				}
			}));
			LightIntensity = Config.Bind<float>(senseSectionTitle, "LightIntensity", 0.6f, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 190
				}
			}));
			LightRange = Config.Bind<float>(senseSectionTitle, "LightRange", 2.5f, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 180
				}
			}));
			LightShadows = Config.Bind<bool>(senseSectionTitle, "LightShadows", false, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 170,
					IsAdvanced = true
				}
			}));
			ExfilLightIntensity = Config.Bind<float>(senseSectionTitle, "Exfil LightIntensity", 1f, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 160
				}
			}));
			ExfilLightRange = Config.Bind<float>(senseSectionTitle, "Exfil LightRange", 50f, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 150
				}
			}));
			ExfilLightShadows = Config.Bind<bool>(senseSectionTitle, "Exfil LightShadows", true, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 140
				}
			}));
			useDof = Config.Bind<bool>(effectsSectionTitle, "useDof", true, new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 100
				}
			}));
			ExfilColor = Config.Bind<Color>(colorsSectionTitle, "ExfilColor", new Color(0.01f, 1f, 0.01f, 1f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 570
				}
			}));
			ExfilUnmetColor = Config.Bind<Color>(colorsSectionTitle, "ExfilUnmetColor", new Color(1f, 0.01f, 0.01f, 1f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 560
				}
			}));
			TextColor = Config.Bind<Color>(colorsSectionTitle, "TextColor", new Color(0.84f, 0.88f, 0.95f, 1f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 550
				}
			}));
			WishListItemsColor = Config.Bind<Color>(colorsSectionTitle, "WishListItemsColor", new Color(1f, 0.01f, 0.2f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 530
				}
			}));
			NonFleaItemsColor = Config.Bind<Color>(colorsSectionTitle, "NonFleaItemsColor", new Color(1f, 0.12f, 0.01f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 520
				}
			}));
			LootableContainerColor = Config.Bind<Color>(colorsSectionTitle, "LootableContainerColor", new Color(0.36f, 0.18f, 1f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 500
				}
			}));
			ObservedLootItemColor = Config.Bind<Color>(colorsSectionTitle, "ObservedLootItemColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 490
				}
			}));
			OthersColor = Config.Bind<Color>(colorsSectionTitle, "OthersColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 480
				}
			}));
			BuildingMaterialsColor = Config.Bind<Color>(colorsSectionTitle, "BuildingMaterialsColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 470
				}
			}));
			ElectronicsColor = Config.Bind<Color>(colorsSectionTitle, "ElectronicsColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 460
				}
			}));
			EnergyElementsColor = Config.Bind<Color>(colorsSectionTitle, "EnergyElementsColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 450
				}
			}));
			FlammableMaterialsColor = Config.Bind<Color>(colorsSectionTitle, "FlammableMaterialsColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 440
				}
			}));
			HouseholdMaterialsColor = Config.Bind<Color>(colorsSectionTitle, "HouseholdMaterialsColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 430
				}
			}));
			MedicalSuppliesColor = Config.Bind<Color>(colorsSectionTitle, "MedicalSuppliesColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 420
				}
			}));
			ToolsColor = Config.Bind<Color>(colorsSectionTitle, "ToolsColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 410
				}
			}));
			ValuablesColor = Config.Bind<Color>(colorsSectionTitle, "ValuablesColor", new Color(0.36f, 0.18f, 1f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 400
				}
			}));
			BackpacksColor = Config.Bind<Color>(colorsSectionTitle, "BackpacksColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 390
				}
			}));
			BodyArmorColor = Config.Bind<Color>(colorsSectionTitle, "BodyArmorColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 380
				}
			}));
			EyewearColor = Config.Bind<Color>(colorsSectionTitle, "EyewearColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 370
				}
			}));
			FacecoversColor = Config.Bind<Color>(colorsSectionTitle, "FacecoversColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 360
				}
			}));
			GearComponentsColor = Config.Bind<Color>(colorsSectionTitle, "GearComponentsColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 350
				}
			}));
			HeadgearColor = Config.Bind<Color>(colorsSectionTitle, "HeadgearColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 340
				}
			}));
			HeadsetsColor = Config.Bind<Color>(colorsSectionTitle, "HeadsetsColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 330
				}
			}));
			SecureContainersColor = Config.Bind<Color>(colorsSectionTitle, "SecureContainersColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 320
				}
			}));
			StorageContainersColor = Config.Bind<Color>(colorsSectionTitle, "StorageContainersColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 310
				}
			}));
			TacticalRigsColor = Config.Bind<Color>(colorsSectionTitle, "TacticalRigsColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 300
				}
			}));
			FunctionalModsColor = Config.Bind<Color>(colorsSectionTitle, "FunctionalModsColor", new Color(0.1f, 0.35f, 0.65f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 290
				}
			}));
			GearModsColor = Config.Bind<Color>(colorsSectionTitle, "GearModsColor", new Color(0.15f, 0.5f, 0.1f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 280
				}
			}));
			VitalPartsColor = Config.Bind<Color>(colorsSectionTitle, "VitalPartsColor", new Color(0.7f, 0.2f, 0.1f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 270
				}
			}));
			AssaultCarbinesColor = Config.Bind<Color>(colorsSectionTitle, "AssaultCarbinesColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 260
				}
			}));
			AssaultRiflesColor = Config.Bind<Color>(colorsSectionTitle, "AssaultRiflesColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 250
				}
			}));
			BoltActionRiflesColor = Config.Bind<Color>(colorsSectionTitle, "BoltActionRiflesColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 240
				}
			}));
			GrenadeLaunchersColor = Config.Bind<Color>(colorsSectionTitle, "GrenadeLaunchersColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 230
				}
			}));
			MachineGunsColor = Config.Bind<Color>(colorsSectionTitle, "MachineGunsColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 220
				}
			}));
			MarksmanRiflesColor = Config.Bind<Color>(colorsSectionTitle, "MarksmanRiflesColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 210
				}
			}));
			MeleeWeaponsColor = Config.Bind<Color>(colorsSectionTitle, "MeleeWeaponsColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 200
				}
			}));
			PistolsColor = Config.Bind<Color>(colorsSectionTitle, "PistolsColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 190
				}
			}));
			SMGsColor = Config.Bind<Color>(colorsSectionTitle, "SMGsColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 180
				}
			}));
			ShotgunsColor = Config.Bind<Color>(colorsSectionTitle, "ShotgunsColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 170
				}
			}));
			SpecialWeaponsColor = Config.Bind<Color>(colorsSectionTitle, "SpecialWeaponsColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 160
				}
			}));
			ThrowablesColor = Config.Bind<Color>(colorsSectionTitle, "ThrowablesColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 150
				}
			}));
			AmmoPacksColor = Config.Bind<Color>(colorsSectionTitle, "AmmoPacksColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 140
				}
			}));
			RoundsColor = Config.Bind<Color>(colorsSectionTitle, "RoundsColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 130
				}
			}));
			DrinksColor = Config.Bind<Color>(colorsSectionTitle, "DrinksColor", new Color(0.13f, 0.66f, 1f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 120
				}
			}));
			FoodColor = Config.Bind<Color>(colorsSectionTitle, "FoodColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 110
				}
			}));
			InjectorsColor = Config.Bind<Color>(colorsSectionTitle, "InjectorsColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 100
				}
			}));
			InjuryTreatmentColor = Config.Bind<Color>(colorsSectionTitle, "InjuryTreatmentColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 90
				}
			}));
			MedkitsColor = Config.Bind<Color>(colorsSectionTitle, "MedkitsColor", new Color(0.3f, 1f, 0.13f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 80
				}
			}));
			PillsColor = Config.Bind<Color>(colorsSectionTitle, "PillsColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 70
				}
			}));
			ElectronicKeysColor = Config.Bind<Color>(colorsSectionTitle, "ElectronicKeysColor", new Color(1f, 0.01f, 0.01f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 60
				}
			}));
			MechanicalKeysColor = Config.Bind<Color>(colorsSectionTitle, "MechanicalKeysColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 50
				}
			}));
			InfoItemsColor = Config.Bind<Color>(colorsSectionTitle, "InfoItemsColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 40
				}
			}));
			QuestItemsColor = Config.Bind<Color>(colorsSectionTitle, "QuestItemsColor", new Color(1f, 1f, 0.01f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 38
				}
			}));
			SpecialEquipmentColor = Config.Bind<Color>(colorsSectionTitle, "SpecialEquipmentColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 30
				}
			}));
			MapsColor = Config.Bind<Color>(colorsSectionTitle, "MapsColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 20
				}
			}));
			MoneyColor = Config.Bind<Color>(colorsSectionTitle, "MoneyColor", new Color(0.84f, 0.88f, 0.95f, 0.8f), new ConfigDescription("", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					Order = 10
				}
			}));
			if (flag)
			{
				ResetDefaults();
			}
		}

		private static void ResetDefaults()
		{
			Size.Value = (float)((ConfigEntryBase)Size).DefaultValue;
			SizeClamp.Value = (float)((ConfigEntryBase)SizeClamp).DefaultValue;
			VerticalOffset.Value = (float)((ConfigEntryBase)VerticalOffset).DefaultValue;
			TextOffset.Value = (float)((ConfigEntryBase)TextOffset).DefaultValue;
			ExfilVerticalOffset.Value = (float)((ConfigEntryBase)ExfilVerticalOffset).DefaultValue;
		}
	}
}
namespace ItemSense.Enums
{
	public enum EnableSense
	{
		Off,
		On,
		OnText
	}
	public enum SenseItemColor
	{
		Default,
		NonFlea,
		WishList
	}
	public enum SenseItemType
	{
		All,
		ObservedLootItem,
		Others,
		BuildingMaterials,
		Electronics,
		EnergyElements,
		FlammableMaterials,
		HouseholdMaterials,
		MedicalSupplies,
		Tools,
		Valuables,
		Backpacks,
		BodyArmor,
		Eyewear,
		Facecovers,
		GearComponents,
		Headgear,
		Headsets,
		SecureContainers,
		StorageContainers,
		TacticalRigs,
		FunctionalMods,
		GearMods,
		VitalParts,
		AssaultCarbines,
		AssaultRifles,
		BoltActionRifles,
		GrenadeLaunchers,
		MachineGuns,
		MarksmanRifles,
		MeleeWeapons,
		Pistols,
		SMGs,
		Shotguns,
		SpecialWeapons,
		Throwables,
		AmmoPacks,
		Rounds,
		Drinks,
		Food,
		Injectors,
		InjuryTreatment,
		Medkits,
		Pills,
		ElectronicKeys,
		MechanicalKeys,
		InfoItems,
		QuestItems,
		SpecialEquipment,
		Maps,
		Money
	}
	public enum SenseWorldType
	{
		Item,
		Container,
		Deadbody,
		Drawer
	}
}
namespace ItemSense.Components
{
	public class SenseConstructor
	{
		public readonly GameObject Root;

		public readonly Transform RootTransform;

		public SenseWorld senseWorld;

		public Color color = Settings.ObservedLootItemColor.Value;

		public Color textColor = Settings.TextColor.Value;

		private Color outlineColor = Color.black;

		public Light light;

		public GameObject textGameObject;

		public Vector3 baseTextLocalPosition;

		public TextMeshPro typeText;

		public TextMeshPro nameText;

		public TextMeshPro descriptionText;


		protected SenseConstructor(GameObject root)
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0016: Unknown result type (might be due to invalid IL or missing references)
			//IL_001b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0021: Unknown result type (might be due to invalid IL or missing references)
			//IL_0026: Unknown result type (might be due to invalid IL or missing references)
			Root = root;
			RootTransform = root.transform;
		}

		public virtual void Construct()
		{
			//IL_0005: Unknown result type (might be due to invalid IL or missing references)
			//IL_000b: Expected Obj, but got Unknown
			//IL_0023: Unknown result type (might be due to invalid IL or missing references)
			//IL_0032: Unknown result type (might be due to invalid IL or missing references)
			//IL_006a: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
			//IL_010c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0116: Expected Obj, but got Unknown
			//IL_014d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0161: Unknown result type (might be due to invalid IL or missing references)
			//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
			//IL_01bf: Expected Obj, but got Unknown
			//IL_023a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0250: Unknown result type (might be due to invalid IL or missing references)
			//IL_025f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0265: Expected Obj, but got Unknown
			//IL_02e0: Unknown result type (might be due to invalid IL or missing references)
			//IL_02f6: Unknown result type (might be due to invalid IL or missing references)
			//IL_0305: Unknown result type (might be due to invalid IL or missing references)
			//IL_030b: Expected Obj, but got Unknown
			//IL_0386: Unknown result type (might be due to invalid IL or missing references)
			//IL_039c: Unknown result type (might be due to invalid IL or missing references)
			GameObject val = new GameObject("Light");
			val.transform.SetParent(RootTransform, false);
			light = val.AddComponent<Light>();
			light.color = new Color(color.r, color.g, color.b, 1f);
			light.shadows = (LightShadows)0;
			light.intensity = 0f;
			light.range = Settings.LightRange.Value;
			((Behaviour)light).enabled = false;
			if (Settings.Enabled.Value == EnableSense.OnText)
			{
				textGameObject = new GameObject("Text");
				textGameObject.transform.SetParent(RootTransform, false);
				RectTransform val2 = textGameObject.AddComponent<RectTransform>();
				((Transform)val2).localPosition = new Vector3(Settings.TextOffset.Value, 0f, 0f);
				baseTextLocalPosition = new Vector3(Settings.TextOffset.Value, 0f, 0f);
				val2.pivot = new Vector2(0f, 0.5f);
				VerticalLayoutGroup val3 = textGameObject.AddComponent<VerticalLayoutGroup>();
				((HorizontalOrVerticalLayoutGroup)val3).spacing = -0.02f;
				((HorizontalOrVerticalLayoutGroup)val3).childForceExpandHeight = false;
				((HorizontalOrVerticalLayoutGroup)val3).childForceExpandWidth = false;
				((HorizontalOrVerticalLayoutGroup)val3).childControlHeight = true;
				((HorizontalOrVerticalLayoutGroup)val3).childControlWidth = true;
				ContentSizeFitter val4 = textGameObject.AddComponent<ContentSizeFitter>();
				val4.horizontalFit = (ContentSizeFitter.FitMode)2;
				val4.verticalFit = (ContentSizeFitter.FitMode)2;
				GameObject val5 = new GameObject("Type");
				val5.transform.SetParent(textGameObject.transform, false);
				typeText = val5.AddComponent<TextMeshPro>();
				((TMP_Text)typeText).autoSizeTextContainer = true;
				((TMP_Text)typeText).fontSize = 0.5f;
				((TMP_Text)typeText).text = "Type";
				((Graphic)typeText).color = new Color(color.r, color.g, color.b, 0f);
				SenseHelper.SetTextOutline(typeText, 0.08f, outlineColor);
				GameObject val6 = new GameObject("Name");
				val6.transform.SetParent(textGameObject.transform, false);
				nameText = val6.AddComponent<TextMeshPro>();
				((TMP_Text)nameText).autoSizeTextContainer = true;
				((TMP_Text)nameText).fontSize = 1f;
				((TMP_Text)nameText).text = "Name";
				((Graphic)nameText).color = new Color(textColor.r, textColor.g, textColor.b, 0f);
				SenseHelper.SetTextOutline(nameText, 0.125f, outlineColor);
				GameObject val7 = new GameObject("Description");
				val7.transform.SetParent(textGameObject.transform, false);
				descriptionText = val7.AddComponent<TextMeshPro>();
				((TMP_Text)descriptionText).autoSizeTextContainer = true;
				((TMP_Text)descriptionText).fontSize = 0.75f;
				((TMP_Text)descriptionText).text = "";
				((Graphic)descriptionText).color = new Color(textColor.r, textColor.g, textColor.b, 0f);
				SenseHelper.SetTextOutline(descriptionText, 0.1f, outlineColor);
			}
		}

		protected void SetLightActive(bool active, float intensity)
		{
			if (!((Object)(object)light == (Object)null))
			{
				((Behaviour)light).enabled = active && intensity > 0.001f;
				light.intensity = (active ? intensity : 0f);
			}
		}

		protected SenseItemColor GetItemColor(Item item, SenseItemColor currentColor)
		{
			return EvaluateItemColor(item, currentColor);
		}

		protected static SenseItemColor EvaluateItemColor(Item item, SenseItemColor currentColor)
		{
			if (item == null)
			{
				return currentColor;
			}
			try
			{
				if (currentColor == SenseItemColor.WishList)
				{
					goto IL_0078;
				}
				Player player = SenseController.Player;
				object obj;
				if (player == null)
				{
					obj = null;
				}
				else
				{
					Profile profile = player.Profile;
					obj = ((profile != null) ? profile.WishlistManager : null);
				}
				EWishlistGroup val = default;
				if (obj != null && SenseController.Player.Profile.WishlistManager.IsInWishlist(item.TemplateId, true, out val))
				{
					goto IL_0078;
				}
				if (currentColor == SenseItemColor.NonFlea || (item.Template != null && !item.Template.CanSellOnRagfair))
				{
					if (!Settings.FleaIncludeAmmo.Value && JsonTypes.TypeTable["5485a8684bdc2da71d8b4567"].IsAssignableFrom(Il2CppType.From(item.GetType())))
					{
						return currentColor;
					}
					if (Settings.EnableFlea.Value)
					{
						return SenseItemColor.NonFlea;
					}
				}
				goto end_IL_000f;
				IL_0078:
				return SenseItemColor.WishList;
				end_IL_000f:;
			}
			catch
			{
			}
			return currentColor;
		}

		public virtual void SetSense(ObservedLootItem observedLootItem)
		{
		}

		public virtual void SetSense(LootableContainer lootableContainer)
		{
		}

		public virtual void SetSense(LocalPlayer DeadPlayer)
		{
		}

		public virtual void SetSense(ExfiltrationPoint ExfiltrationPoint)
		{
		}



		public virtual void UpdateSense()
		{
		}

		public virtual void UpdateSenseLocation()
		{
		}

		public virtual void UpdateIntensity(float Intensity)
		{
		}

		public virtual void RemoveSense()
		{
		}
	}
	public class SenseContainer : SenseConstructor
	{
		public LootableContainer lootableContainer;

		public bool emptyLootableContainer;

		public int itemCount;

		public string ContainerId;

		public bool Drawer;

		public SenseContainer(GameObject root)
			: base(root)
		{
		}

		public static bool TryPeekNonEmpty(LootableContainer container)
		{
			if (TryScan(container, out var count, out var _))
			{
				return count > 0;
			}
			return false;
		}

		private static bool TryScan(LootableContainer container, out int count, out SenseItemColor senseItemColor)
		{
			//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ee: Expected Obj, but got Unknown
			count = 0;
			senseItemColor = SenseItemColor.Default;
			if ((Object)(object)container == (Object)null)
			{
				return false;
			}
			try
			{
				if ((Object)(object)((Component)container).gameObject == (Object)null || !((Component)container).gameObject.activeSelf)
				{
					return false;
				}
				ItemController itemOwner = container.ItemOwner;
				if (((itemOwner != null) ? itemOwner.RootItem : null) == null)
				{
					return false;
				}
				CompoundItem val = ((Il2CppObjectBase)itemOwner.RootItem).TryCast<CompoundItem>();
				if (val == null)
				{
					return false;
				}
				foreach (Item item in Il2CppCollections.AllItems((Item)(object)val))
				{
					if (item == null || (object)item == val)
					{
						continue;
					}
					count++;
					Player player = SenseController.Player;
					object obj;
					if (player == null)
					{
						obj = null;
					}
					else
					{
						Profile profile = player.Profile;
						obj = ((profile != null) ? profile.WishlistManager : null);
					}
					if (obj != null)
					{
						senseItemColor = SenseConstructor.EvaluateItemColor(item, senseItemColor);
					}
				}
				return true;
			}
			catch (Exception ex)
			{
				ManualLogSource log = SensePlugin.Log;
				bool flag = default;
				BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(33, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("[sense] container scan failed: ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex.GetType().Name);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(": ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex.Message);
				}
				log.LogWarning(val2);
				return false;
			}
		}

		public override void SetSense(LootableContainer LootableContainer)
		{
			//IL_0337: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
			//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
			//IL_0125: Unknown result type (might be due to invalid IL or missing references)
			//IL_012a: Unknown result type (might be due to invalid IL or missing references)
			//IL_015d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0162: Unknown result type (might be due to invalid IL or missing references)
			//IL_01b2: Unknown result type (might be due to invalid IL or missing references)
			//IL_03cc: Unknown result type (might be due to invalid IL or missing references)
			//IL_01f6: Unknown result type (might be due to invalid IL or missing references)
			//IL_029d: Unknown result type (might be due to invalid IL or missing references)
			lootableContainer = LootableContainer;
			if (!TryScan(lootableContainer, out itemCount, out var senseItemColor) || itemCount == 0)
			{
				senseWorld?.CancelSense();
				return;
			}
			Drawer = senseWorld != null && senseWorld.SenseWorldType == SenseWorldType.Drawer;
			emptyLootableContainer = false;
			try
			{
				ContainerId = lootableContainer.Id;
			}
			catch
			{
				ContainerId = null;
			}
			switch (senseItemColor)
			{
			case SenseItemColor.Default:
				color = Settings.ObservedLootItemColor.Value;
				break;
			case SenseItemColor.NonFlea:
				color = Settings.NonFleaItemsColor.Value;
				break;
			case SenseItemColor.WishList:
				color = Settings.WishListItemsColor.Value;
				break;
			}
			if ((Object)(object)light != (Object)null)
			{
				light.color = new Color(color.r, color.g, color.b, 1f);
				light.intensity = 0f;
				light.range = Settings.LightRange.Value;
				light.shadows = (LightShadows)0;
				((Behaviour)light).enabled = false;
			}
			if ((Object)(object)typeText != (Object)null)
			{
				((TMP_Text)typeText).fontSize = 0.5f;
				((TMP_Text)typeText).text = SenseHelper.Localized("container", (EStringCase)0);
				((Graphic)typeText).color = new Color(color.r, color.g, color.b, 0f);
			}
			if ((Object)(object)nameText != (Object)null)
			{
				((TMP_Text)nameText).fontSize = 1f;
				string text = "Container";
				try
				{
					ItemController itemOwner = lootableContainer.ItemOwner;
					text = ((itemOwner != null) ? itemOwner.ContainerName : null) ?? text;
				}
				catch
				{
				}
				((TMP_Text)nameText).text = "<b>" + text + "</b>";
				((Graphic)nameText).color = new Color(textColor.r, textColor.g, textColor.b, 0f);
			}
			if ((Object)(object)descriptionText != (Object)null)
			{
				((TMP_Text)descriptionText).fontSize = 0.75f;
				((TMP_Text)descriptionText).text = (Settings.ContainerLootcount.Value ? (SenseHelper.Localized("loot", (EStringCase)0) + " " + itemCount) : "");
				((Graphic)descriptionText).color = new Color(textColor.r, textColor.g, textColor.b, 0f);
			}
		}



		public override void UpdateSense()
		{
			//IL_0090: Unknown result type (might be due to invalid IL or missing references)
			//IL_0095: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
			//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
			//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
			//IL_012a: Unknown result type (might be due to invalid IL or missing references)
			//IL_012f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0180: Unknown result type (might be due to invalid IL or missing references)
			//IL_018a: Unknown result type (might be due to invalid IL or missing references)
			//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
			//IL_0234: Unknown result type (might be due to invalid IL or missing references)
			//IL_023e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0283: Unknown result type (might be due to invalid IL or missing references)
			//IL_028d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0310: Unknown result type (might be due to invalid IL or missing references)
			//IL_031a: Unknown result type (might be due to invalid IL or missing references)
			if (!TryScan(lootableContainer, out itemCount, out var senseItemColor) || itemCount == 0)
			{
				senseWorld?.CancelSense();
				return;
			}
			try
			{
				ContainerId = lootableContainer.Id;
			}
			catch
			{
			}
			switch (senseItemColor)
			{
			case SenseItemColor.Default:
				color = Settings.ObservedLootItemColor.Value;
				break;
			case SenseItemColor.NonFlea:
				color = Settings.NonFleaItemsColor.Value;
				break;
			case SenseItemColor.WishList:
				color = Settings.WishListItemsColor.Value;
				break;
			}
			if ((Object)(object)light != (Object)null)
			{
				light.color = new Color(color.r, color.g, color.b, 1f);
				light.range = Settings.LightRange.Value;
				light.shadows = (LightShadows)0;
			}
			if ((Object)(object)typeText != (Object)null)
			{
				((Graphic)typeText).color = new Color(color.r, color.g, color.b, ((Graphic)typeText).color.a);
			}
			if ((Object)(object)nameText != (Object)null)
			{
				((Graphic)nameText).color = new Color(textColor.r, textColor.g, textColor.b, ((Graphic)nameText).color.a);
			}
			if ((Object)(object)descriptionText != (Object)null)
			{
				((TMP_Text)descriptionText).text = (Settings.ContainerLootcount.Value ? (SenseHelper.Localized("loot", (EStringCase)0) + " " + itemCount) : "");
				((Graphic)descriptionText).color = new Color(textColor.r, textColor.g, textColor.b, ((Graphic)descriptionText).color.a);
			}
		}

		public override void UpdateIntensity(float Intensity)
		{
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
			//IL_010f: Unknown result type (might be due to invalid IL or missing references)
			//IL_014f: Unknown result type (might be due to invalid IL or missing references)
			float num = ((senseWorld != null && senseWorld.DisableGlow) ? 0f : (Settings.LightIntensity.Value * Intensity * (Drawer ? 0.25f : 1f)));
			SetLightActive(num > 0f, num);
			if ((Object)(object)typeText != (Object)null)
			{
				((Graphic)typeText).color = new Color(color.r, color.g, color.b, Intensity);
			}
			if ((Object)(object)nameText != (Object)null)
			{
				((Graphic)nameText).color = new Color(textColor.r, textColor.g, textColor.b, Intensity);
			}
			if ((Object)(object)descriptionText != (Object)null)
			{
				((Graphic)descriptionText).color = new Color(textColor.r, textColor.g, textColor.b, Intensity);
			}
		}

		public override void RemoveSense()
		{
		}
	}
	public sealed class SenseController
	{
		public static Player Player;

		public static Player.PlayerInventoryController inventoryControllerClass;

		public static RaycastHit hit;

		public static LayerMask LowLayerMask;

		public static LayerMask HighLayerMask;

		public static LayerMask FoliageLayerMask;

		public static float CooldownTime = 0f;

		public static float AlwaysOnTime = 0f;

		public static float Radius = 0f;

		public static PrismEffects prismEffects;

		public static float lastDoubleClickTime = 0f;

		public static Vector3[] SenseOverlapLocations = new Vector3[9]
		{
			Vector3.zero,
			Vector3.forward,
			Vector3.back,
			Vector3.left,
			Vector3.right,
			Vector3.forward + Vector3.left,
			Vector3.forward + Vector3.right,
			Vector3.back + Vector3.left,
			Vector3.back + Vector3.right
		};

		public static int CurrentOverlapLocation = 9;

		public static LayerMask BoxInteractiveLayerMask;

		public static LayerMask BoxDeadbodyLayerMask;

		public static int[] CurrentOverlapCount = new int[9];

		public static Il2CppReferenceArray<Collider> CurrentOverlapLoctionColliders = new Il2CppReferenceArray<Collider>(100L);

		public static Dictionary<int, SenseWorld> SenseWorlds = new Dictionary<int, SenseWorld>();

		public static List<SenseDeadPlayer> DeadPlayers = new List<SenseDeadPlayer>();

		public static List<SenseExfil> SenseExfils = new List<SenseExfil>();

		public static SenseExfil ClosestSenseExfil = null;

		public static Transform parent;

		public static string scene;

		private static bool _active;

		private static bool _raidArmed;

		private static bool _exfilsBuilt;

		private static int _diagOverlapHits;

		private static int _diagCreated;

		private const int MaxLiveSenseWorlds = 256;

		private const int MaxCreatePerOverlapBox = 4096;

		private const int MaxConstructPerFrame = 4;

		private static int _constructBudget;

		private static int _diagSkippedNonLoot;

		internal static void OnRaidStarted()
		{
			_raidArmed = true;
			SensePlugin.Log.LogInfo((object)"[raid] sense armed; waiting for the local player");
		}

		internal static void OnRaidEnded()
		{
			if (_raidArmed || _active)
			{
				Deactivate();
				SensePlugin.Log.LogInfo((object)"[raid] sense torn down");
			}
		}

		internal static void RecordDeath(Player victim)
		{
			//IL_0047: Unknown result type (might be due to invalid IL or missing references)
			//IL_004d: Expected Obj, but got Unknown
			//IL_0028: Unknown result type (might be due to invalid IL or missing references)
			if (!_active || (Object)(object)victim == (Object)null)
			{
				return;
			}
			try
			{
				IPlayer lastAggressor = victim.LastAggressor;
				DeadPlayers.Add(new SenseDeadPlayer(victim, (lastAggressor == null) ? ((Player)null) : new Player(((Il2CppObjectBase)lastAggressor).Pointer)));
			}
			catch (Exception ex)
			{
				ManualLogSource log = SensePlugin.Log;
				bool flag = default;
				BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(36, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("[sense] could not record a death: ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.GetType().Name);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(": ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
				}
				log.LogWarning(val);
			}
		}

		internal static void CapturePrismEffects(PrismEffects effects)
		{
			if (!((Object)(object)effects == (Object)null) && !(((Object)((Component)effects).gameObject).name != "FPS Camera"))
			{
				prismEffects = effects;
				effects.debugDofPass = false;
				effects.dofForceEnableMedian = false;
				effects.dofBokehFactor = 157f;
				effects.dofFocusDistance = 2f;
				effects.dofNearFocusDistance = 100f;
				effects.dofRadius = 0f;
			}
		}

		private static bool TryActivate()
		{
			//IL_0055: Unknown result type (might be due to invalid IL or missing references)
			//IL_005a: Unknown result type (might be due to invalid IL or missing references)
			//IL_008a: Unknown result type (might be due to invalid IL or missing references)
			//IL_008f: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
			//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
			//IL_0109: Unknown result type (might be due to invalid IL or missing references)
			//IL_010e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0126: Unknown result type (might be due to invalid IL or missing references)
			//IL_012b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0135: Unknown result type (might be due to invalid IL or missing references)
			//IL_013f: Expected Obj, but got Unknown
			//IL_018e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0194: Expected Obj, but got Unknown
			if (!Singleton<GameWorld>.Instantiated)
			{
				return false;
			}
			GameWorld instance = Singleton<GameWorld>.Instance;
			Player val = ((instance != null) ? instance.MainPlayer : null);
			if ((Object)(object)val == (Object)null || ((Il2CppObjectBase)val).Pointer == IntPtr.Zero)
			{
				return false;
			}
			Player = val;
			InventoryController inventoryController = val.InventoryController;
			inventoryControllerClass = ((inventoryController != null) ? ((Il2CppObjectBase)inventoryController).TryCast<Player.PlayerInventoryController>() : null);
			Scene activeScene = SceneManager.GetActiveScene();
			scene = activeScene.name;
			LowLayerMask = (LayerMask)(LayerMask.GetMask(new string[3] { "Terrain", "LowPolyCollider", "HitCollider" }));
			HighLayerMask = (LayerMask)(LayerMask.GetMask(new string[3] { "Terrain", "HighPolyCollider", "HitCollider" }));
			FoliageLayerMask = (LayerMask)(LayerMask.GetMask(new string[4] { "Terrain", "HighPolyCollider", "HitCollider", "Foliage" }));
			BoxInteractiveLayerMask = (LayerMask)(LayerMask.GetMask(new string[1] { "Interactive" }));
			BoxDeadbodyLayerMask = (LayerMask)(LayerMask.GetMask(new string[1] { "Deadbody" }));
			CooldownTime = Settings.Cooldown.Value;
			AlwaysOnTime = 0f;
			Radius = 0f;
			CurrentOverlapLocation = 9;
			_exfilsBuilt = false;
			_active = true;
			ManualLogSource log = SensePlugin.Log;
			bool flag = default;
			BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(25, 1, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("[raid] sense active on '");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(scene);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("'");
			}
			log.LogInfo(val2);
			LogLayerDiagnostics();
			return true;
		}

		private static void LogLayerDiagnostics()
		{
			//IL_009b: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a2: Expected Obj, but got Unknown
			//IL_005a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0060: Expected Obj, but got Unknown
			string[] array = new string[7] { "Interactive", "Deadbody", "Terrain", "LowPolyCollider", "HighPolyCollider", "HitCollider", "Foliage" };
			bool flag = default;
			foreach (string text in array)
			{
				if (LayerMask.NameToLayer(text) < 0)
				{
					ManualLogSource log = SensePlugin.Log;
					BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(44, 1, out flag);
					if (flag)
					{
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("[diag] layer '");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text);
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("' does not exist in this build");
					}
					log.LogWarning(val);
				}
			}
			ManualLogSource log2 = SensePlugin.Log;
			BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(46, 4, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("[diag] masks interactive=");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(BoxInteractiveLayerMask.value);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" deadbody=");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(BoxDeadbodyLayerMask.value);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" ");
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("low=");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(LowLayerMask.value);
				((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" high=");
				((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(HighLayerMask.value);
			}
			log2.LogInfo(val2);
		}

		private static void Deactivate()
		{
			Clear();
			Player = null;
			inventoryControllerClass = null;
			prismEffects = null;
			_active = false;
			_raidArmed = false;
			_exfilsBuilt = false;
		}

		public static void Tick()
		{
			//IL_0070: Unknown result type (might be due to invalid IL or missing references)
			//IL_0076: Expected Obj, but got Unknown
			if (!Singleton<GameWorld>.Instantiated)
			{
				if (_active || _raidArmed)
				{
					OnRaidEnded();
				}
			}
			else
			{
				if (!_active && !TryActivate())
				{
					return;
				}
				if ((Object)(object)Player == (Object)null || ((Il2CppObjectBase)Player).Pointer == IntPtr.Zero)
				{
					Deactivate();
					return;
				}
				_constructBudget = MaxConstructPerFrame;
				try
				{
					UpdateSense();
				}
				catch (Exception ex)
				{
					ManualLogSource log = SensePlugin.Log;
					bool flag = default;
					BepInExErrorLogInterpolatedStringHandler val = new BepInExErrorLogInterpolatedStringHandler(21, 1, out flag);
					if (flag)
					{
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("[sense] tick failed: ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<Exception>(ex);
					}
					log.LogError(val);
				}
				DriveSenseObjects();
			}
		}

		internal static bool TryConsumeConstructBudget()
		{
			if (_constructBudget <= 0)
			{
				return false;
			}
			_constructBudget--;
			return true;
		}

		private static void DriveSenseObjects()
		{
			//IL_0047: Unknown result type (might be due to invalid IL or missing references)
			//IL_004e: Expected Obj, but got Unknown
			//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f5: Expected Obj, but got Unknown
			bool flag = default;
			if (SenseWorlds.Count > 0)
			{
				SenseWorld[] array = SenseWorlds.Values.ToArray();
				foreach (SenseWorld senseWorld in array)
				{
					if (senseWorld == null || senseWorld.IsRemoved)
					{
						continue;
					}
					try
					{
						senseWorld.Tick();
					}
					catch (Exception ex)
					{
						ManualLogSource log = SensePlugin.Log;
						BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(29, 2, out flag);
						if (flag)
						{
							((BepInExLogInterpolatedStringHandler)val).AppendLiteral("[sense] world tick failed: ");
							((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.GetType().Name);
							((BepInExLogInterpolatedStringHandler)val).AppendLiteral(": ");
							((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
						}
						log.LogWarning(val);
						try
						{
							senseWorld.RemoveSense();
						}
						catch (Exception exRemove)
						{
							SensePlugin.Log.LogWarning((object)("[sense] world remove failed: " + exRemove.GetType().Name + ": " + exRemove.Message));
						}
						SenseWorlds.Remove(senseWorld.Id);
					}
				}
			}
			if (SenseExfils.Count <= 0)
			{
				LayoutSenseLabels();
				return;
			}
			SenseExfil[] array2 = SenseExfils.ToArray();
			foreach (SenseExfil senseExfil in array2)
			{
				if (senseExfil == null || senseExfil.IsRemoved)
				{
					continue;
				}
				try
				{
					senseExfil.Tick();
				}
				catch (Exception ex2)
				{
					ManualLogSource log2 = SensePlugin.Log;
					BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(29, 2, out flag);
					if (flag)
					{
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("[sense] exfil tick failed: ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex2.GetType().Name);
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral(": ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex2.Message);
					}
					log2.LogWarning(val);
					senseExfil.RemoveSense();
				}
			}
			LayoutSenseLabels();
		}

		private sealed class SenseLabelBlock
		{
			public Transform Parent;

			public GameObject[] Objects;

			public Vector3[] BaseLocals;

			public TextMeshPro[] Texts;

			public float xMin;

			public float xMax;

			public float yMin;

			public float yMax;

			public float Depth;
		}

		private static readonly List<SenseLabelBlock> _labelBlocks = new List<SenseLabelBlock>();

		private static readonly List<SenseLabelBlock> _placedLabels = new List<SenseLabelBlock>();

		private const float LabelScreenGap = 2f;

		private const float LabelMinIntensity = 0.02f;

		private static bool _layoutWarned;

		private static void LayoutSenseLabels()
		{
			Camera cam = Camera.main;
			if ((Object)(object)cam == (Object)null)
			{
				return;
			}
			try
			{
				_labelBlocks.Clear();
				foreach (SenseWorld senseWorld in SenseWorlds.Values)
				{
					if (senseWorld == null || senseWorld.IsRemoved || !senseWorld.Enabled || senseWorld.Intensity <= LabelMinIntensity)
					{
						continue;
					}
					SenseConstructor constructor = senseWorld.Constructor;
					if (constructor == null || (Object)(object)constructor.textGameObject == (Object)null || !constructor.textGameObject.activeInHierarchy)
					{
						continue;
					}
					Transform parent = constructor.textGameObject.transform.parent;
					if ((Object)(object)parent == (Object)null)
					{
						continue;
					}
					SenseLabelBlock block = new SenseLabelBlock();
					block.Parent = parent;
					block.Objects = new GameObject[1] { constructor.textGameObject };
					block.BaseLocals = new Vector3[1] { constructor.baseTextLocalPosition };
					block.Texts = new TextMeshPro[3] { constructor.typeText, constructor.nameText, constructor.descriptionText };
					_labelBlocks.Add(block);
				}
				SenseExfil[] exfils = SenseExfils.ToArray();
				foreach (SenseExfil exfil in exfils)
				{
					if (exfil == null || exfil.IsRemoved || !exfil.Enabled || exfil.Intensity <= LabelMinIntensity)
					{
						continue;
					}
					if ((Object)(object)exfil.textGameObject == (Object)null || !exfil.textGameObject.activeInHierarchy)
					{
						continue;
					}
					Transform parent = exfil.textGameObject.transform.parent;
					if ((Object)(object)parent == (Object)null)
					{
						continue;
					}
					SenseLabelBlock block = new SenseLabelBlock();
					block.Parent = parent;
					if ((Object)(object)exfil.distanceText != (Object)null)
					{
						block.Objects = new GameObject[2] { exfil.textGameObject, ((Component)exfil.distanceText).gameObject };
						block.BaseLocals = new Vector3[2] { exfil.baseTextLocalPosition, exfil.baseDistanceLocalPosition };
					}
					else
					{
						block.Objects = new GameObject[1] { exfil.textGameObject };
						block.BaseLocals = new Vector3[1] { exfil.baseTextLocalPosition };
					}
					block.Texts = new TextMeshPro[4] { exfil.typeText, exfil.nameText, exfil.descriptionText, exfil.distanceText };
					_labelBlocks.Add(block);
				}
				if (_labelBlocks.Count == 0)
				{
					return;
				}
				for (int i = 0; i < _labelBlocks.Count; i++)
				{
					SenseLabelBlock block2 = _labelBlocks[i];
					for (int j = 0; j < block2.Objects.Length; j++)
					{
						block2.Objects[j].transform.position = block2.Parent.TransformPoint(block2.BaseLocals[j]);
					}
				}
				int num = Screen.height;
				int num2 = Screen.width;
				if (num <= 0 || num2 <= 0)
				{
					return;
				}
				int num3 = 0;
				for (int k = 0; k < _labelBlocks.Count; k++)
				{
					SenseLabelBlock block3 = _labelBlocks[k];
					float xMin = float.PositiveInfinity;
					float xMax = float.NegativeInfinity;
					float yMin = float.PositiveInfinity;
					float yMax = float.NegativeInfinity;
					bool flag = false;
					for (int l = 0; l < block3.Texts.Length; l++)
					{
						TextMeshPro textMeshPro = block3.Texts[l];
						if ((Object)(object)textMeshPro == (Object)null || !((Component)textMeshPro).gameObject.activeInHierarchy)
						{
							continue;
						}
						Rect rect = ((TMP_Text)textMeshPro).rectTransform.rect;
						Vector3[] array2 = new Vector3[4];
						bool flag2 = rect.width > 0.0001f && rect.height > 0.0001f;
						if (flag2)
						{
							array2[0] = new Vector3(rect.x, rect.y, 0f);
							array2[1] = new Vector3(rect.x + rect.width, rect.y, 0f);
							array2[2] = new Vector3(rect.x + rect.width, rect.y + rect.height, 0f);
							array2[3] = new Vector3(rect.x, rect.y + rect.height, 0f);
						}
						else
						{
							Bounds textBounds = textMeshPro.textBounds;
							if (textBounds.extents.x <= 0.0001f || textBounds.extents.y <= 0.0001f)
							{
								continue;
							}
							float num4 = textBounds.center.z + textBounds.extents.z;
							array2[0] = new Vector3(textBounds.center.x - textBounds.extents.x, textBounds.center.y - textBounds.extents.y, num4);
							array2[1] = new Vector3(textBounds.center.x + textBounds.extents.x, textBounds.center.y - textBounds.extents.y, num4);
							array2[2] = new Vector3(textBounds.center.x + textBounds.extents.x, textBounds.center.y + textBounds.extents.y, num4);
							array2[3] = new Vector3(textBounds.center.x - textBounds.extents.x, textBounds.center.y + textBounds.extents.y, num4);
						}
						bool flag3 = true;
						for (int m = 0; m < 4; m++)
						{
							Vector3 vector = ((Component)textMeshPro).transform.TransformPoint(array2[m]);
							Vector3 vector2 = cam.WorldToScreenPoint(vector);
							if (vector2.z <= 0.001f)
							{
								flag3 = false;
								break;
							}
							xMin = Mathf.Min(xMin, vector2.x);
							xMax = Mathf.Max(xMax, vector2.x);
							yMin = Mathf.Min(yMin, vector2.y);
							yMax = Mathf.Max(yMax, vector2.y);
						}
						if (flag3)
						{
							flag = true;
						}
					}
					if (!flag)
					{
						continue;
					}
					if (xMax < 0f || xMin > (float)num2 || yMax < 0f || yMin > (float)num)
					{
						continue;
					}
					Vector3 vector3 = block3.Parent.TransformPoint(block3.BaseLocals[0]);
					Vector3 vector4 = cam.WorldToScreenPoint(vector3);
					if (vector4.z <= 0.001f)
					{
						continue;
					}
					block3.xMin = xMin;
					block3.xMax = xMax;
					block3.yMin = yMin;
					block3.yMax = yMax;
					block3.Depth = vector4.z;
					_labelBlocks[num3++] = block3;
				}
				_labelBlocks.RemoveRange(num3, _labelBlocks.Count - num3);
				if (_labelBlocks.Count == 0)
				{
					return;
				}
				_labelBlocks.Sort((SenseLabelBlock a, SenseLabelBlock b) =>
				{
					int num5 = a.yMin.CompareTo(b.yMin);
					if (num5 != 0)
					{
						return num5;
					}
					num5 = a.xMin.CompareTo(b.xMin);
					if (num5 != 0)
					{
						return num5;
					}
					return a.Depth.CompareTo(b.Depth);
				});
				_placedLabels.Clear();
				float halfFovRad = cam.fieldOfView * 0.5f * ((float)Math.PI / 180f);
				float orthoScale = cam.orthographic ? (2f * cam.orthographicSize) : 0f;
				for (int n = 0; n < _labelBlocks.Count; n++)
				{
					SenseLabelBlock block4 = _labelBlocks[n];
					float num6 = 0f;
					for (int num7 = 0; num7 < 64; num7++)
					{
						bool flag4 = false;
						for (int num8 = 0; num8 < _placedLabels.Count; num8++)
						{
							SenseLabelBlock senseLabelBlock = _placedLabels[num8];
							if (block4.xMin < senseLabelBlock.xMax && block4.xMax > senseLabelBlock.xMin && block4.yMin < senseLabelBlock.yMax + LabelScreenGap && block4.yMax > senseLabelBlock.yMin - LabelScreenGap)
							{
								float num9 = senseLabelBlock.yMax + LabelScreenGap;
								if (num9 > block4.yMin + 0.0001f)
								{
									float num10 = num9 - block4.yMin;
									block4.yMin += num10;
									block4.yMax += num10;
									num6 += num10;
									flag4 = true;
								}
							}
						}
						if (!flag4)
						{
							break;
						}
					}
					_placedLabels.Add(block4);
					if (num6 > 0.0001f)
					{
						float num11;
						if (cam.orthographic)
						{
							num11 = (float)num / Mathf.Max(0.0001f, orthoScale);
						}
						else
						{
							float num12 = 2f * block4.Depth * (float)Math.Tan(halfFovRad);
							num11 = (float)num / Mathf.Max(0.0001f, num12);
						}
						float num13 = num6 / Mathf.Max(0.0001f, num11);
						Vector3 vector5 = cam.transform.up * num13;
						for (int num14 = 0; num14 < block4.Objects.Length; num14++)
						{
							block4.Objects[num14].transform.position = block4.Parent.TransformPoint(block4.BaseLocals[num14]) + vector5;
						}
					}
				}
			}
			catch (Exception ex)
			{
				if (!_layoutWarned)
				{
					_layoutWarned = true;
					SensePlugin.Log.LogWarning((object)("[sense] label layout failed: " + ex.GetType().Name + ": " + ex.Message));
				}
			}
		}

		private static void UpdateSense()
		{
			//IL_001d: Unknown result type (might be due to invalid IL or missing references)
			//IL_002c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0048: Unknown result type (might be due to invalid IL or missing references)
			//IL_004d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0052: Unknown result type (might be due to invalid IL or missing references)
			//IL_006e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0087: Unknown result type (might be due to invalid IL or missing references)
			//IL_008c: Unknown result type (might be due to invalid IL or missing references)
			//IL_035d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0125: Unknown result type (might be due to invalid IL or missing references)
			//IL_012f: Expected Obj, but got Unknown
			//IL_0156: Unknown result type (might be due to invalid IL or missing references)
			//IL_0162: Unknown result type (might be due to invalid IL or missing references)
			if (Settings.Enabled.Value == EnableSense.Off)
			{
				return;
			}
			if (CurrentOverlapLocation <= 8)
			{
				int num = Physics.OverlapBoxNonAlloc(Player.Position + SenseOverlapLocations[CurrentOverlapLocation] * ((float)Settings.Radius.Value * 2f / 3f), Vector3.one * ((float)Settings.Radius.Value * 2f / 3f), CurrentOverlapLoctionColliders, Quaternion.Euler(0f, 0f, 0f), (int)BoxInteractiveLayerMask, (QueryTriggerInteraction)2);
				_diagOverlapHits += num;
				int num2 = 0;
				bool flag = false;
				for (int i = 0; i < num; i++)
				{
					Collider val = ((Il2CppArrayBase<Collider>)(object)CurrentOverlapLoctionColliders)[i];
					if ((Object)(object)val == (Object)null)
					{
						continue;
					}
					if (!IsLootInteractive(((Component)val).gameObject))
					{
						_diagSkippedNonLoot++;
						continue;
					}
					int instanceID = ((Object)val).GetInstanceID();
					SenseWorlds.TryGetValue(instanceID, out SenseWorld existing);
					if (existing != null && existing.IsRemoved)
					{
						SenseWorlds.Remove(instanceID);
						existing = null;
					}
					if (existing == null)
					{
						if (SenseWorlds.Count >= MaxLiveSenseWorlds || num2 >= MaxCreatePerOverlapBox)
						{
							flag = true;
							break;
						}
						SenseWorld senseWorld = new SenseWorld(new GameObject("SenseWorld"));
						senseWorld.OwnerCollider = val;
						senseWorld.OwnerGameObject = ((Component)val).gameObject;
						senseWorld.Id = instanceID;
						float num3 = Vector3.Distance(Player.Position, ((Component)val).transform.position) / Math.Max(0.01f, Settings.Speed.Value);
						senseWorld.Delay = num3 + (float)SenseWorlds.Count * 0.02f;
						SenseWorlds.Add(senseWorld.Id, senseWorld);
						senseWorld.Initialize();
						_diagCreated++;
						num2++;
					}
					else
					{
						existing.RestartSense();
					}
				}
				CurrentOverlapLocation++;
				if (CurrentOverlapLocation > 8)
				{
					SensePlugin.Log.LogInfo((object)($"[diag] sweep done: {_diagOverlapHits} hit(s), {_diagCreated} created, {_diagSkippedNonLoot} non-loot skipped, {SenseWorlds.Count} live" + ((flag || SenseWorlds.Count >= MaxLiveSenseWorlds) ? $" (capped at {MaxLiveSenseWorlds})" : "")));
					_diagOverlapHits = 0;
					_diagCreated = 0;
					_diagSkippedNonLoot = 0;
				}
			}
			else if (Settings.SenseAlwaysOn.Value)
			{
				AlwaysOnTime += Time.deltaTime;
				if (AlwaysOnTime > Settings.AlwaysOnFrequency.Value)
				{
					AlwaysOnTime = 0f;
					CurrentOverlapLocation = 0;
					SenseDeadBodies();
				}
			}
			if (CooldownTime < Settings.Cooldown.Value)
			{
				CooldownTime += Time.deltaTime;
			}
			if (Input.GetKeyDown(Settings.SenseKey.Value.MainKey))
			{
				if (Settings.DoubleClick.Value)
				{
					float num4 = Time.time - lastDoubleClickTime;
					lastDoubleClickTime = Time.time;
					if (num4 <= 0.5f && CooldownTime >= Settings.Cooldown.Value)
					{
						TriggerSense();
					}
				}
				else if (CooldownTime >= Settings.Cooldown.Value)
				{
					TriggerSense();
				}
			}
			if (Radius < (float)Mathf.Max(Settings.Radius.Value, Settings.DeadPlayerRadius.Value))
			{
				Radius += Settings.Speed.Value * Time.deltaTime;
			}
		}

		private static void TriggerSense()
		{
			//IL_000a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0010: Expected Obj, but got Unknown
			//IL_0077: Unknown result type (might be due to invalid IL or missing references)
			//IL_007d: Expected Obj, but got Unknown
			//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d5: Expected Obj, but got Unknown
			//IL_0145: Unknown result type (might be due to invalid IL or missing references)
			//IL_014b: Expected Obj, but got Unknown
			//IL_01e0: Unknown result type (might be due to invalid IL or missing references)
			//IL_01e6: Expected Obj, but got Unknown
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			ManualLogSource log = SensePlugin.Log;
			bool flag = default;
			BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(44, 2, out flag);
			if (flag)
			{
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("[diag] sense triggered at ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<Vector3>(Player.Position);
				((BepInExLogInterpolatedStringHandler)val).AppendLiteral("; sweeping radius ");
				((BepInExLogInterpolatedStringHandler)val).AppendFormatted<int>(Settings.Radius.Value);
			}
			log.LogInfo(val);
			CooldownTime = 0f;
			CurrentOverlapLocation = 0;
			_diagSkippedNonLoot = 0;
			try
			{
				SenseDeadBodies();
			}
			catch (Exception ex)
			{
				ManualLogSource log2 = SensePlugin.Log;
				BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(34, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("[sense] SenseDeadBodies failed: ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex.GetType().Name);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(": ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex.Message);
				}
				log2.LogWarning(val2);
			}
			try
			{
				ShowSenseExfils();
			}
			catch (Exception ex2)
			{
				ManualLogSource log3 = SensePlugin.Log;
				BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(34, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("[sense] ShowSenseExfils failed: ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex2.GetType().Name);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(": ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex2.Message);
				}
				log3.LogWarning(val2);
			}
			Radius = 0f;
			try
			{
				if ((Object)(object)prismEffects != (Object)null)
				{
					prismEffects.useDof = false;
				}
			}
			catch (Exception ex3)
			{
				ManualLogSource log4 = SensePlugin.Log;
				BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(37, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("[sense] prismEffects clear failed: ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex3.GetType().Name);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(": ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex3.Message);
				}
				log4.LogWarning(val2);
				prismEffects = null;
			}
		}

		private static bool IsLootInteractive(GameObject go)
		{
			if ((Object)(object)go == (Object)null)
			{
				return false;
			}
			try
			{
				if (!Settings.EnableLooseLoot.Value && !Settings.EnableContainers.Value)
				{
					return false;
				}
				if (Settings.EnableLooseLoot.Value && (Object)(object)(go.GetComponent(Il2CppType.Of<ObservedLootItem>()) ?? go.GetComponentInParent(Il2CppType.Of<ObservedLootItem>())) != (Object)null)
				{
					return true;
				}
				if (Settings.EnableContainers.Value && (Object)(object)(go.GetComponent(Il2CppType.Of<LootableContainer>()) ?? go.GetComponentInParent(Il2CppType.Of<LootableContainer>())) != (Object)null)
				{
					return true;
				}
			}
			catch
			{
				return false;
			}
			return false;
		}

		public static void SenseDeadBodies()
		{
			//IL_0052: Unknown result type (might be due to invalid IL or missing references)
			//IL_0058: Unknown result type (might be due to invalid IL or missing references)
			//IL_008e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0098: Expected Obj, but got Unknown
			//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
			//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
			if (!Settings.EnableBodies.Value)
			{
				return;
			}
			SenseDeadPlayer[] array = DeadPlayers.ToArray();
			for (int i = 0; i < array.Length; i++)
			{
				Player victim = array[i].victim;
				if (!((Object)(object)victim == (Object)null) && !(((Il2CppObjectBase)victim).Pointer == IntPtr.Zero) && Vector3.Distance(Player.Position, victim.Position) < (float)Settings.DeadPlayerRadius.Value)
				{
					int instanceID = ((Object)victim).GetInstanceID();
					SenseWorlds.TryGetValue(instanceID, out SenseWorld existingCorpse);
					if (existingCorpse != null && existingCorpse.IsRemoved)
					{
						SenseWorlds.Remove(instanceID);
						existingCorpse = null;
					}
					if (existingCorpse == null)
					{
						if (SenseWorlds.Count >= MaxLiveSenseWorlds)
						{
							break;
						}
						SenseWorld senseWorld = new SenseWorld(new GameObject("SenseWorld"));
						senseWorld.OwnerGameObject = ((Component)victim).gameObject;
						senseWorld.Id = instanceID;
						senseWorld.Delay = Vector3.Distance(Player.Position, victim.Position) / Math.Max(0.01f, Settings.Speed.Value);
						senseWorld.Lazy = false;
						senseWorld.SenseWorldType = SenseWorldType.Deadbody;
						senseWorld.SenseDeadPlayer = ((Il2CppObjectBase)victim).TryCast<LocalPlayer>();
						SenseWorlds.Add(senseWorld.Id, senseWorld);
						senseWorld.Initialize();
					}
					else
					{
						existingCorpse.RestartSense();
					}
				}
			}
		}

		public static void ShowSenseExfils()
		{
			//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
			//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
			if (!Settings.EnableExfilSense.Value || (scene != null && (scene.StartsWith("Factory", StringComparison.OrdinalIgnoreCase) || scene.StartsWith("Laboratory", StringComparison.OrdinalIgnoreCase))))
			{
				return;
			}
			BuildExfils();
			float num = 1E+10f;
			if (ClosestSenseExfil != null && (Object)(object)ClosestSenseExfil.light != (Object)null)
			{
				ClosestSenseExfil.light.shadows = (LightShadows)0;
			}
			SenseExfil[] array = SenseExfils.ToArray();
			foreach (SenseExfil senseExfil in array)
			{
				if (senseExfil != null && !senseExfil.IsRemoved)
				{
					if ((Object)(object)Player != (Object)null && Vector3.Distance(senseExfil.RootTransform.position, ((Component)Player).gameObject.transform.position) < num)
					{
						ClosestSenseExfil = senseExfil;
						num = Vector3.Distance(senseExfil.RootTransform.position, ((Component)Player).gameObject.transform.position);
					}
					if (senseExfil.Intensity > 0.5f)
					{
						senseExfil.LifeSpan = 0f;
						senseExfil.UpdateSense();
					}
					else
					{
						senseExfil.ShowSense();
					}
				}
			}
			if (Settings.ExfilLightShadows.Value && ClosestSenseExfil != null && (Object)(object)ClosestSenseExfil.light != (Object)null)
			{
				ClosestSenseExfil.light.shadows = (LightShadows)1;
			}
		}

		private static void BuildExfils()
		{
			//IL_0109: Unknown result type (might be due to invalid IL or missing references)
			//IL_0110: Expected Obj, but got Unknown
			//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d0: Expected Obj, but got Unknown
			if (_exfilsBuilt)
			{
				return;
			}
			_exfilsBuilt = true;
			bool flag = default;
			try
			{
				GameWorld instance = Singleton<GameWorld>.Instance;
				ExfiltrationController val = ((instance != null) ? instance.ExfiltrationController : null);
				if (val == null)
				{
					SensePlugin.Log.LogWarning((object)"[sense] no exfiltration controller; extract markers stay off");
					return;
				}
				int num = 0;
				if (GameUtils.IsScavRaid(Player))
				{
					Il2CppReferenceArray<ScavExfiltrationPoint> scavExfiltrationPoints = val.ScavExfiltrationPoints;
					if (scavExfiltrationPoints != null)
					{
						foreach (ScavExfiltrationPoint item in (Il2CppArrayBase<ScavExfiltrationPoint>)(object)scavExfiltrationPoints)
						{
							num += TryBuildExfil((ExfiltrationPoint)(object)item);
						}
					}
				}
				else
				{
					Il2CppReferenceArray<ExfiltrationPoint> exfiltrationPoints = val.ExfiltrationPoints;
					if (exfiltrationPoints != null)
					{
						foreach (ExfiltrationPoint item2 in (Il2CppArrayBase<ExfiltrationPoint>)(object)exfiltrationPoints)
						{
							num += TryBuildExfil(item2);
						}
					}
				}
				ManualLogSource log = SensePlugin.Log;
				BepInExInfoLogInterpolatedStringHandler val2 = new BepInExInfoLogInterpolatedStringHandler(32, 1, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("[sense] built ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<int>(num);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(" extract marker(s)");
				}
				log.LogInfo(val2);
			}
			catch (Exception ex)
			{
				ManualLogSource log2 = SensePlugin.Log;
				BepInExErrorLogInterpolatedStringHandler val3 = new BepInExErrorLogInterpolatedStringHandler(37, 1, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("[sense] extract marker setup failed: ");
					((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<Exception>(ex);
				}
				log2.LogError(val3);
			}
		}

		private static int TryBuildExfil(ExfiltrationPoint point)
		{
			//IL_0018: Unknown result type (might be due to invalid IL or missing references)
			//IL_0022: Expected Obj, but got Unknown
			if ((Object)(object)point == (Object)null || !((Behaviour)point).isActiveAndEnabled)
			{
				return 0;
			}
			SenseExfil senseExfil = new SenseExfil(new GameObject("SenseExfil"));
			senseExfil.Initialize();
			senseExfil.SetSense(point);
			senseExfil.Construct();
			SenseExfils.Add(senseExfil);
			return 1;
		}

		public static void Clear()
		{
			SenseWorld[] array = SenseWorlds.Values.ToArray();
			for (int i = 0; i < array.Length; i++)
			{
				array[i]?.RemoveSense();
			}
			SenseWorlds.Clear();
			SenseExfil[] array2 = SenseExfils.ToArray();
			for (int i = 0; i < array2.Length; i++)
			{
				array2[i]?.RemoveSense();
			}
			SenseExfils.Clear();
			ClosestSenseExfil = null;
			DeadPlayers.Clear();
		}

		static SenseController()
		{
			//IL_0045: Unknown result type (might be due to invalid IL or missing references)
			//IL_004a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0051: Unknown result type (might be due to invalid IL or missing references)
			//IL_0056: Unknown result type (might be due to invalid IL or missing references)
			//IL_005d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0062: Unknown result type (might be due to invalid IL or missing references)
			//IL_0069: Unknown result type (might be due to invalid IL or missing references)
			//IL_006e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0075: Unknown result type (might be due to invalid IL or missing references)
			//IL_007a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0081: Unknown result type (might be due to invalid IL or missing references)
			//IL_0086: Unknown result type (might be due to invalid IL or missing references)
			//IL_008b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0090: Unknown result type (might be due to invalid IL or missing references)
			//IL_0097: Unknown result type (might be due to invalid IL or missing references)
			//IL_009c: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
			//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
			//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		}
	}
	public class SenseDeadPlayerView(GameObject root) : SenseConstructor(root)
	{
		public LocalPlayer DeadPlayer;

		public Corpse corpse;

		public bool emptyDeadPlayer = true;

		public string Name;

		public string RoleName;

		public override void SetSense(LocalPlayer LocalPlayer)
		{
			//IL_0299: Unknown result type (might be due to invalid IL or missing references)
			//IL_029e: Unknown result type (might be due to invalid IL or missing references)
			//IL_029f: Unknown result type (might be due to invalid IL or missing references)
			//IL_02a1: Unknown result type (might be due to invalid IL or missing references)
			//IL_02b7: Expected I4, but got Unknown
			//IL_0351: Unknown result type (might be due to invalid IL or missing references)
			//IL_0356: Unknown result type (might be due to invalid IL or missing references)
			//IL_0363: Unknown result type (might be due to invalid IL or missing references)
			//IL_0368: Unknown result type (might be due to invalid IL or missing references)
			//IL_0375: Unknown result type (might be due to invalid IL or missing references)
			//IL_037a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0398: Unknown result type (might be due to invalid IL or missing references)
			//IL_039d: Unknown result type (might be due to invalid IL or missing references)
			//IL_03bb: Unknown result type (might be due to invalid IL or missing references)
			//IL_03c0: Unknown result type (might be due to invalid IL or missing references)
			//IL_0410: Unknown result type (might be due to invalid IL or missing references)
			//IL_0454: Unknown result type (might be due to invalid IL or missing references)
			//IL_04de: Unknown result type (might be due to invalid IL or missing references)
			//IL_0552: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ef: Expected I4, but got Unknown
			//IL_05b6: Unknown result type (might be due to invalid IL or missing references)
			//IL_0150: Unknown result type (might be due to invalid IL or missing references)
			DeadPlayer = LocalPlayer;
			if ((Object)(object)DeadPlayer != (Object)null && ((Component)DeadPlayer).gameObject.activeSelf)
			{
				corpse = ((Component)((Component)DeadPlayer).gameObject.transform).GetComponent<Corpse>();
				emptyDeadPlayer = false;
				SenseItemColor senseItemColor = SenseItemColor.Default;
				EPlayerSide side;
				if ((Object)(object)SenseController.Player != (Object)null && SenseController.Player.Profile != null && SenseController.Player.Profile.WishlistManager != null && ((Player)DeadPlayer).Profile != null)
				{
					side = ((Player)DeadPlayer).Side;
					switch ((int)side - 1)
					{
					case 0:
						RoleName = "USEC";
						Name = ((Player)DeadPlayer).Profile.Nickname;
						break;
					case 1:
						RoleName = "BEAR";
						Name = ((Player)DeadPlayer).Profile.Nickname;
						break;
					case 3:
						RoleName = SenseHelper.Localized(WildSpawnTypeExtension.GetScavRoleKey(((Player)DeadPlayer).Profile.Info.Settings.Role), (EStringCase)2);
						Name = SenseHelper.Transliterate(((Player)DeadPlayer).Profile.Nickname);
						break;
					}
					foreach (Item item in Il2CppCollections.PlayerRaidItems(((Player)DeadPlayer).Profile.Inventory))
					{
						if (item.CurrentAddress != null)
						{
							if (item.Parent.Container != null && item.Parent.Container.ParentItem != null && JsonTypes.TypeTable["5448bf274bdc2dfc2f8b456a"].IsAssignableFrom(Il2CppType.From(item.Parent.Container.ParentItem.GetType())))
							{
								continue;
							}
							Slot val = ((Il2CppObjectBase)item.Parent.Container).TryCast<Slot>();
							if (val != null && (val.Name == "Dogtag" || val.Name == "SecuredContainer" || val.Name == "Scabbard" || val.Name == "ArmBand"))
							{
								continue;
							}
						}
						if (emptyDeadPlayer)
						{
							emptyDeadPlayer = false;
						}
						senseItemColor = GetItemColor(item, senseItemColor);
					}
				}
				side = ((Player)DeadPlayer).Side;
				switch (senseItemColor)
				{
				case SenseItemColor.Default:
					color = Settings.ObservedLootItemColor.Value;
					break;
				case SenseItemColor.NonFlea:
					color = Settings.NonFleaItemsColor.Value;
					break;
				case SenseItemColor.WishList:
					color = Settings.WishListItemsColor.Value;
					break;
				}
					if ((Object)(object)light != (Object)null)
				{
					light.color = new Color(color.r, color.g, color.b, 1f);
					light.intensity = 0f;
					light.range = Settings.LightRange.Value;
				}
				if ((Object)(object)typeText != (Object)null)
				{
					((TMP_Text)typeText).fontSize = 0.5f;
					((TMP_Text)typeText).text = RoleName;
					((Graphic)typeText).color = new Color(color.r, color.g, color.b, 0f);
				}
				if ((Object)(object)nameText != (Object)null)
				{
					((TMP_Text)nameText).fontSize = 1f;
					((TMP_Text)nameText).text = "<b>" + Name + "</b>";
					((Graphic)nameText).color = new Color(textColor.r, textColor.g, textColor.b, 0f);
				}
				if ((Object)(object)descriptionText != (Object)null)
				{
					((TMP_Text)descriptionText).fontSize = 0.75f;
					((TMP_Text)descriptionText).text = "";
					((Graphic)descriptionText).color = new Color(textColor.r, textColor.g, textColor.b, 0f);
				}
			}
			else if (senseWorld != null)
			{
				senseWorld.CancelSense();
			}
		}

		public override void UpdateSense()
		{
			//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
			//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
			//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
			//IL_01c6: Unknown result type (might be due to invalid IL or missing references)
			//IL_01dc: Expected I4, but got Unknown
			//IL_0276: Unknown result type (might be due to invalid IL or missing references)
			//IL_027b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0288: Unknown result type (might be due to invalid IL or missing references)
			//IL_028d: Unknown result type (might be due to invalid IL or missing references)
			//IL_029a: Unknown result type (might be due to invalid IL or missing references)
			//IL_029f: Unknown result type (might be due to invalid IL or missing references)
			//IL_02bd: Unknown result type (might be due to invalid IL or missing references)
			//IL_02c2: Unknown result type (might be due to invalid IL or missing references)
			//IL_02e0: Unknown result type (might be due to invalid IL or missing references)
			//IL_02e5: Unknown result type (might be due to invalid IL or missing references)
			//IL_0336: Unknown result type (might be due to invalid IL or missing references)
			//IL_0340: Unknown result type (might be due to invalid IL or missing references)
			//IL_0384: Unknown result type (might be due to invalid IL or missing references)
			//IL_03ee: Unknown result type (might be due to invalid IL or missing references)
			//IL_03f8: Unknown result type (might be due to invalid IL or missing references)
			//IL_044d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0457: Unknown result type (might be due to invalid IL or missing references)
			//IL_04bc: Unknown result type (might be due to invalid IL or missing references)
			//IL_04c6: Unknown result type (might be due to invalid IL or missing references)
			if ((Object)(object)DeadPlayer != (Object)null && ((Component)DeadPlayer).gameObject.activeSelf)
			{
				emptyDeadPlayer = false;
				SenseItemColor senseItemColor = SenseItemColor.Default;
				if ((Object)(object)SenseController.Player != (Object)null && SenseController.Player.Profile != null && SenseController.Player.Profile.WishlistManager != null && ((Player)DeadPlayer).Profile != null)
				{
					foreach (Item item in Il2CppCollections.PlayerRaidItems(((Player)DeadPlayer).Profile.Inventory))
					{
						if (item.CurrentAddress != null)
						{
							if (item.Parent.Container != null && item.Parent.Container.ParentItem != null && JsonTypes.TypeTable["5448bf274bdc2dfc2f8b456a"].IsAssignableFrom(Il2CppType.From(item.Parent.Container.ParentItem.GetType())))
							{
								continue;
							}
							Slot val = ((Il2CppObjectBase)item.Parent.Container).TryCast<Slot>();
							if (val != null && (val.Name == "Dogtag" || val.Name == "SecuredContainer" || val.Name == "Scabbard" || val.Name == "ArmBand"))
							{
								continue;
							}
						}
						if (emptyDeadPlayer)
						{
							emptyDeadPlayer = false;
						}
						senseItemColor = GetItemColor(item, senseItemColor);
					}
				}
				EPlayerSide side = ((Player)DeadPlayer).Side;
				switch (senseItemColor)
				{
				case SenseItemColor.Default:
					color = Settings.ObservedLootItemColor.Value;
					break;
				case SenseItemColor.NonFlea:
					color = Settings.NonFleaItemsColor.Value;
					break;
				case SenseItemColor.WishList:
					color = Settings.WishListItemsColor.Value;
					break;
				}
					if ((Object)(object)light != (Object)null)
				{
					light.color = new Color(color.r, color.g, color.b, 1f);
					light.range = Settings.LightRange.Value;
				}
				if ((Object)(object)typeText != (Object)null)
				{
					((TMP_Text)typeText).fontSize = 0.5f;
					((Graphic)typeText).color = new Color(color.r, color.g, color.b, ((Graphic)typeText).color.a);
				}
				if ((Object)(object)nameText != (Object)null)
				{
					((TMP_Text)nameText).fontSize = 1f;
					((Graphic)nameText).color = new Color(textColor.r, textColor.g, textColor.b, ((Graphic)nameText).color.a);
				}
				if ((Object)(object)descriptionText != (Object)null)
				{
					((TMP_Text)descriptionText).fontSize = 0.75f;
					((TMP_Text)descriptionText).text = "";
					((Graphic)descriptionText).color = new Color(textColor.r, textColor.g, textColor.b, ((Graphic)descriptionText).color.a);
				}
			}
			else if (senseWorld != null)
			{
				senseWorld.CancelSense();
			}
		}



		public override void UpdateIntensity(float Intensity)
		{
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
			//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
			//IL_013a: Unknown result type (might be due to invalid IL or missing references)
			float num = ((senseWorld != null && senseWorld.DisableGlow) ? 0f : (Settings.LightIntensity.Value * Intensity));
			SetLightActive(num > 0f, num);
			if ((Object)(object)typeText != (Object)null)
			{
				((Graphic)typeText).color = new Color(color.r, color.g, color.b, Intensity);
			}
			if ((Object)(object)nameText != (Object)null)
			{
				((Graphic)nameText).color = new Color(textColor.r, textColor.g, textColor.b, Intensity);
			}
			if ((Object)(object)descriptionText != (Object)null)
			{
				((Graphic)descriptionText).color = new Color(textColor.r, textColor.g, textColor.b, Intensity);
			}
		}

		public override void UpdateSenseLocation()
		{
			//IL_0029: Unknown result type (might be due to invalid IL or missing references)
			//IL_002e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0038: Unknown result type (might be due to invalid IL or missing references)
			//IL_0047: Unknown result type (might be due to invalid IL or missing references)
			//IL_004c: Unknown result type (might be due to invalid IL or missing references)
			if ((Object)(object)corpse != (Object)null)
			{
				Root.transform.parent.position = ((InteractableObject)corpse).TrackableTransform.position + Vector3.up * 3f * Settings.VerticalOffset.Value;
			}
		}

		public override void RemoveSense()
		{
		}
	}
	public sealed class SenseDriver : MonoBehaviour
	{
		public SenseDriver(IntPtr ptr)
			: base(ptr)
		{
		}

		private void Update()
		{
			//IL_0012: Unknown result type (might be due to invalid IL or missing references)
			//IL_0018: Expected Obj, but got Unknown
			try
			{
				SenseController.Tick();
			}
			catch (Exception ex)
			{
				ManualLogSource log = SensePlugin.Log;
				bool flag = default;
				BepInExErrorLogInterpolatedStringHandler val = new BepInExErrorLogInterpolatedStringHandler(28, 1, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("[sense] driver tick failed: ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<Exception>(ex);
				}
				log.LogError(val);
			}
		}

		internal static void Install()
		{
			//IL_000a: Unknown result type (might be due to invalid IL or missing references)
			//IL_000f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0015: Expected Obj, but got Unknown
			//IL_0015: Unknown result type (might be due to invalid IL or missing references)
			ClassInjector.RegisterTypeInIl2Cpp<SenseDriver>();
			GameObject val = new GameObject("SPT.ItemSense");
			Object.DontDestroyOnLoad((Object)val);
			((Object)val).hideFlags = (HideFlags)61;
			val.AddComponent<SenseDriver>();
			SensePlugin.Log.LogInfo((object)"[startup] SenseDriver registered");
		}
	}
	public sealed class SenseExfil
	{
		public readonly GameObject Root;

		public readonly Transform RootTransform;

		public ExfiltrationPoint exfiltrationPoint;

		public Color color = Color.green;

		public Color textColor = Settings.TextColor.Value;

		private Color outlineColor = Color.black;

		public Light light;

		public GameObject textGameObject;

		public Vector3 baseTextLocalPosition;

		public Vector3 baseDistanceLocalPosition;

		public TextMeshPro typeText;

		public TextMeshPro nameText;

		public TextMeshPro descriptionText;

		public TextMeshPro distanceText;

		public float Delay;

		public float LifeSpan;

		private bool disableGlow;

		private bool updateIntensity;

		private bool starting = true;

		private float lastDrawUpdateTime;

		public float Intensity;

		public bool Enabled;

		private Il2CppSystem.Action _nvgUnsubscribe;

		public bool IsRemoved { get; private set; }

		public SenseExfil(GameObject root)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_0011: Unknown result type (might be due to invalid IL or missing references)
			//IL_0016: Unknown result type (might be due to invalid IL or missing references)
			//IL_001c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0021: Unknown result type (might be due to invalid IL or missing references)
			Root = root;
			RootTransform = root.transform;
		}

		public void Initialize()
		{
			disableGlow = SenseHelper.IsNightVisionActive(SenseController.Player);
			Player player = SenseController.Player;
			Player.SlotObserver<NightVisionComponent> val = ((player != null) ? player.NightVisionObserver : null);
			if (val != null)
			{
				_nvgUnsubscribe = val.Changed.Subscribe(DelegateSupport.ConvertDelegate<Il2CppSystem.Action>((System.Action)NVGChanged));
			}
		}

		public void SetSense(ExfiltrationPoint ExfiltrationPoint)
		{
			//IL_0018: Unknown result type (might be due to invalid IL or missing references)
			//IL_001d: Unknown result type (might be due to invalid IL or missing references)
			//IL_002c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0031: Unknown result type (might be due to invalid IL or missing references)
			//IL_0050: Unknown result type (might be due to invalid IL or missing references)
			exfiltrationPoint = ExfiltrationPoint;
			RootTransform.position = ((Component)exfiltrationPoint).transform.position + Vector3.up * Settings.ExfilVerticalOffset.Value;
			RootTransform.localScale = new Vector3(-50f, 50f, 50f);
		}

		public void Construct()
		{
			//IL_0005: Unknown result type (might be due to invalid IL or missing references)
			//IL_000b: Expected Obj, but got Unknown
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			//IL_002e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0066: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
			//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
			//IL_0104: Expected Obj, but got Unknown
			//IL_0136: Unknown result type (might be due to invalid IL or missing references)
			//IL_014a: Unknown result type (might be due to invalid IL or missing references)
			//IL_01a2: Unknown result type (might be due to invalid IL or missing references)
			//IL_01a8: Expected Obj, but got Unknown
			//IL_0223: Unknown result type (might be due to invalid IL or missing references)
			//IL_0239: Unknown result type (might be due to invalid IL or missing references)
			//IL_0248: Unknown result type (might be due to invalid IL or missing references)
			//IL_024e: Expected Obj, but got Unknown
			//IL_02c9: Unknown result type (might be due to invalid IL or missing references)
			//IL_02df: Unknown result type (might be due to invalid IL or missing references)
			//IL_02ee: Unknown result type (might be due to invalid IL or missing references)
			//IL_02f4: Expected Obj, but got Unknown
			//IL_036f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0385: Unknown result type (might be due to invalid IL or missing references)
			//IL_0394: Unknown result type (might be due to invalid IL or missing references)
			//IL_039b: Expected Obj, but got Unknown
			//IL_03c4: Unknown result type (might be due to invalid IL or missing references)
			//IL_0443: Unknown result type (might be due to invalid IL or missing references)
			//IL_0459: Unknown result type (might be due to invalid IL or missing references)
			GameObject val = new GameObject("Light");
			val.transform.SetParent(RootTransform, false);
			light = val.AddComponent<Light>();
			light.color = new Color(color.r, color.g, color.b, 1f);
			light.shadows = (LightShadows)0;
			light.intensity = 0f;
			light.range = Settings.ExfilLightRange.Value;
			((Behaviour)light).enabled = false;
			textGameObject = new GameObject("Text");
			textGameObject.transform.SetParent(RootTransform, false);
			RectTransform val3 = textGameObject.AddComponent<RectTransform>();
			((Transform)val3).localPosition = new Vector3(0.1f, 0f, 0f);
			baseTextLocalPosition = new Vector3(0.1f, 0f, 0f);
			val3.pivot = new Vector2(0f, 0.5f);
			VerticalLayoutGroup val4 = textGameObject.AddComponent<VerticalLayoutGroup>();
			((HorizontalOrVerticalLayoutGroup)val4).spacing = -0.02f;
			((HorizontalOrVerticalLayoutGroup)val4).childForceExpandHeight = false;
			((HorizontalOrVerticalLayoutGroup)val4).childForceExpandWidth = false;
			((HorizontalOrVerticalLayoutGroup)val4).childControlHeight = true;
			((HorizontalOrVerticalLayoutGroup)val4).childControlWidth = true;
			ContentSizeFitter val5 = textGameObject.AddComponent<ContentSizeFitter>();
			val5.horizontalFit = (ContentSizeFitter.FitMode)2;
			val5.verticalFit = (ContentSizeFitter.FitMode)2;
			GameObject val6 = new GameObject("Type");
			val6.transform.SetParent(textGameObject.transform, false);
			typeText = val6.AddComponent<TextMeshPro>();
			((TMP_Text)typeText).autoSizeTextContainer = true;
			((TMP_Text)typeText).fontSize = 0.5f;
			((TMP_Text)typeText).text = "Type";
			((Graphic)typeText).color = new Color(color.r, color.g, color.b, 0f);
			SenseHelper.SetTextOutline(typeText, 0.08f, outlineColor);
			GameObject val7 = new GameObject("Name");
			val7.transform.SetParent(textGameObject.transform, false);
			nameText = val7.AddComponent<TextMeshPro>();
			((TMP_Text)nameText).autoSizeTextContainer = true;
			((TMP_Text)nameText).fontSize = 1f;
			((TMP_Text)nameText).text = "Name";
			((Graphic)nameText).color = new Color(textColor.r, textColor.g, textColor.b, 0f);
			SenseHelper.SetTextOutline(nameText, 0.125f, outlineColor);
			GameObject val8 = new GameObject("Description");
			val8.transform.SetParent(textGameObject.transform, false);
			descriptionText = val8.AddComponent<TextMeshPro>();
			((TMP_Text)descriptionText).autoSizeTextContainer = true;
			((TMP_Text)descriptionText).fontSize = 0.75f;
			((TMP_Text)descriptionText).text = "";
			((Graphic)descriptionText).color = new Color(textColor.r, textColor.g, textColor.b, 0f);
			SenseHelper.SetTextOutline(descriptionText, 0.1f, outlineColor);
			GameObject val9 = new GameObject("Distance");
			val9.transform.SetParent(RootTransform, false);
			val9.transform.localPosition = new Vector3(0f, -0.13f, 0f);
			baseDistanceLocalPosition = new Vector3(0f, -0.13f, 0f);
			distanceText = val9.AddComponent<TextMeshPro>();
			((TMP_Text)distanceText).alignment = (TextAlignmentOptions)514;
			((TMP_Text)distanceText).autoSizeTextContainer = true;
			((TMP_Text)distanceText).fontSize = 0.75f;
			((TMP_Text)distanceText).text = "Distance";
			((Graphic)distanceText).color = new Color(color.r, color.g, color.b, 0f);
			SenseHelper.SetTextOutline(distanceText, 0.1f, outlineColor);
			Enabled = false;
			Root.SetActive(false);
		}

		public void ShowSense()
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_0011: Unknown result type (might be due to invalid IL or missing references)
			//IL_0016: Unknown result type (might be due to invalid IL or missing references)
			//IL_009c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0090: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
			//IL_0135: Unknown result type (might be due to invalid IL or missing references)
			//IL_01c4: Unknown result type (might be due to invalid IL or missing references)
			//IL_0227: Unknown result type (might be due to invalid IL or missing references)
			//IL_0293: Unknown result type (might be due to invalid IL or missing references)
			//IL_0352: Unknown result type (might be due to invalid IL or missing references)
			//IL_03f4: Unknown result type (might be due to invalid IL or missing references)
			//IL_0396: Unknown result type (might be due to invalid IL or missing references)
			//IL_03a5: Unknown result type (might be due to invalid IL or missing references)
			color = Color.green;
			textColor = Settings.TextColor.Value;
			if ((Object)(object)exfiltrationPoint != (Object)null && ((Component)exfiltrationPoint).gameObject.activeSelf && (Object)(object)SenseController.Player != (Object)null && exfiltrationPoint.InfiltrationMatch(SenseController.Player))
			{
				bool flag = HasUnmetRequirements(exfiltrationPoint);
				color = (flag ? Settings.ExfilUnmetColor.Value : Settings.ExfilColor.Value);
				if ((Object)(object)light != (Object)null)
				{
					light.color = new Color(color.r, color.g, color.b, 1f);
					light.intensity = 0f;
					light.range = Settings.ExfilLightRange.Value;
				}
				if ((Object)(object)typeText != (Object)null)
				{
					((TMP_Text)typeText).fontSize = 0.5f;
					((TMP_Text)typeText).text = SenseHelper.Localized("exfil", (EStringCase)0);
					((Graphic)typeText).color = new Color(color.r, color.g, color.b, 0f);
				}
				if ((Object)(object)nameText != (Object)null)
				{
					((TMP_Text)nameText).fontSize = 1f;
					((TMP_Text)nameText).text = "<b>" + SenseHelper.Localized(exfiltrationPoint.Settings.Name, (EStringCase)0) + "</b><color=#" + ColorUtility.ToHtmlStringRGB(color) + "><size=50%><voffset=0.5em> " + exfiltrationPoint.Settings.ExfiltrationTime + "s";
					((Graphic)nameText).color = new Color(textColor.r, textColor.g, textColor.b, 0f);
				}
				if ((Object)(object)descriptionText != (Object)null)
				{
					((TMP_Text)descriptionText).fontSize = 0.75f;
					string text = "";
					if (flag)
					{
						foreach (string item in (Il2CppArrayBase<string>)(object)exfiltrationPoint.GetTips(SenseController.Player.ProfileId))
						{
							text = text + item + "\n";
						}
					}
					((TMP_Text)descriptionText).overrideColorTags = true;
					((TMP_Text)descriptionText).text = text;
					((Graphic)descriptionText).color = new Color(textColor.r, textColor.g, textColor.b, 0f);
				}
				if ((Object)(object)distanceText != (Object)null)
				{
					((TMP_Text)distanceText).fontSize = 0.5f;
					if ((Object)(object)Camera.main != (Object)null)
					{
						((TMP_Text)distanceText).text = (int)Vector3.Distance(RootTransform.position, ((Component)Camera.main).transform.position) + "m";
					}
					((Graphic)distanceText).color = new Color(color.r, color.g, color.b, 0f);
				}
				Root.SetActive(true);
				Enabled = true;
				LifeSpan = 0f;
				starting = true;
				Intensity = 0f;
				updateIntensity = true;
			}
			if ((Object)(object)exfiltrationPoint == (Object)null)
			{
				RemoveSense();
			}
		}

		public void UpdateSense()
		{
			//IL_0081: Unknown result type (might be due to invalid IL or missing references)
			//IL_0075: Unknown result type (might be due to invalid IL or missing references)
			//IL_0086: Unknown result type (might be due to invalid IL or missing references)
			//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
			//IL_0120: Unknown result type (might be due to invalid IL or missing references)
			//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
			//IL_0208: Unknown result type (might be due to invalid IL or missing references)
			//IL_027a: Unknown result type (might be due to invalid IL or missing references)
			//IL_033f: Unknown result type (might be due to invalid IL or missing references)
			//IL_03e7: Unknown result type (might be due to invalid IL or missing references)
			//IL_0383: Unknown result type (might be due to invalid IL or missing references)
			//IL_0392: Unknown result type (might be due to invalid IL or missing references)
			if ((Object)(object)exfiltrationPoint != (Object)null && ((Component)exfiltrationPoint).gameObject.activeSelf && (Object)(object)SenseController.Player != (Object)null && exfiltrationPoint.InfiltrationMatch(SenseController.Player))
			{
				bool flag = HasUnmetRequirements(exfiltrationPoint);
				color = (flag ? Settings.ExfilUnmetColor.Value : Settings.ExfilColor.Value);
				if ((Object)(object)light != (Object)null)
				{
					light.color = new Color(color.r, color.g, color.b, 1f);
					light.range = Settings.ExfilLightRange.Value;
				}
				if ((Object)(object)typeText != (Object)null)
				{
					((TMP_Text)typeText).fontSize = 0.5f;
					((TMP_Text)typeText).text = SenseHelper.Localized("exfil", (EStringCase)0);
					((Graphic)typeText).color = new Color(color.r, color.g, color.b, color.a);
				}
				if ((Object)(object)nameText != (Object)null)
				{
					((TMP_Text)nameText).fontSize = 1f;
					((TMP_Text)nameText).text = "<b>" + SenseHelper.Localized(exfiltrationPoint.Settings.Name, (EStringCase)0) + "</b><color=#" + ColorUtility.ToHtmlStringRGB(color) + "><size=50%><voffset=0.5em> " + exfiltrationPoint.Settings.ExfiltrationTime + "s";
					((Graphic)nameText).color = new Color(textColor.r, textColor.g, textColor.b, textColor.a);
				}
				if ((Object)(object)descriptionText != (Object)null)
				{
					((TMP_Text)descriptionText).fontSize = 0.75f;
					string text = "";
					if (flag)
					{
						foreach (string item in (Il2CppArrayBase<string>)(object)exfiltrationPoint.GetTips(SenseController.Player.ProfileId))
						{
							text = text + item + "\n";
						}
					}
					((TMP_Text)descriptionText).overrideColorTags = true;
					((TMP_Text)descriptionText).text = text;
					((Graphic)descriptionText).color = new Color(textColor.r, textColor.g, textColor.b, textColor.a);
				}
				if ((Object)(object)distanceText != (Object)null)
				{
					((TMP_Text)distanceText).fontSize = 0.5f;
					if ((Object)(object)Camera.main != (Object)null)
					{
						((TMP_Text)distanceText).text = (int)Vector3.Distance(RootTransform.position, ((Component)Camera.main).transform.position) + "m";
					}
					((Graphic)distanceText).color = new Color(color.r, color.g, color.b, color.a);
				}
			}
			if ((Object)(object)exfiltrationPoint == (Object)null)
			{
				RemoveSense();
			}
		}

		public void Tick()
		{
			//IL_0115: Unknown result type (might be due to invalid IL or missing references)
			//IL_0125: Unknown result type (might be due to invalid IL or missing references)
			//IL_0139: Unknown result type (might be due to invalid IL or missing references)
			//IL_0143: Unknown result type (might be due to invalid IL or missing references)
			//IL_017f: Unknown result type (might be due to invalid IL or missing references)
			//IL_018e: Unknown result type (might be due to invalid IL or missing references)
			if (!Enabled)
			{
				return;
			}
			if (updateIntensity)
			{
				if (starting)
				{
					Intensity += Settings.IntensitySpeed.Value * Time.deltaTime;
					if (Intensity >= 1f)
					{
						updateIntensity = false;
						starting = false;
					}
				}
				else
				{
					Intensity -= Settings.IntensitySpeed.Value * Time.deltaTime;
					if (Intensity <= 0f)
					{
						starting = true;
						updateIntensity = false;
						Enabled = false;
						Root.SetActive(false);
						return;
					}
				}
				UpdateIntensity(Intensity);
			}
			else if (!starting)
			{
				LifeSpan += Time.deltaTime;
				if (LifeSpan > Settings.ExfilDuration.Value)
				{
					updateIntensity = true;
				}
			}
			lastDrawUpdateTime += Time.deltaTime;
			if ((Object)(object)Camera.main != (Object)null)
			{
				RootTransform.LookAt(new Vector3(((Component)Camera.main).transform.position.x, RootTransform.position.y, ((Component)Camera.main).transform.position.z));
				if (lastDrawUpdateTime >= 1f && (Object)(object)distanceText != (Object)null)
				{
					lastDrawUpdateTime = 0f;
					((TMP_Text)distanceText).text = (int)Vector3.Distance(RootTransform.position, ((Component)Camera.main).transform.position) + "m";
				}
			}
		}

		public void RemoveSense()
		{
			//IL_0036: Unknown result type (might be due to invalid IL or missing references)
			//IL_003c: Expected Obj, but got Unknown
			if (IsRemoved)
			{
				return;
			}
			IsRemoved = true;
			if (_nvgUnsubscribe != null)
			{
				try
				{
					_nvgUnsubscribe.Invoke();
				}
				catch (Exception ex)
				{
					ManualLogSource log = SensePlugin.Log;
					bool flag = default;
					BepInExWarningLogInterpolatedStringHandler val = new BepInExWarningLogInterpolatedStringHandler(49, 2, out flag);
					if (flag)
					{
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral("[sense] exfil night-vision unsubscribe failed: ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.GetType().Name);
						((BepInExLogInterpolatedStringHandler)val).AppendLiteral(": ");
						((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(ex.Message);
					}
					log.LogWarning(val);
				}
				_nvgUnsubscribe = null;
			}
			SenseController.SenseExfils.Remove(this);
			if ((Object)(object)Root != (Object)null)
			{
				Object.Destroy((Object)(object)Root);
			}
		}

		private void UpdateIntensity(float Intensity)
		{
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
			//IL_0117: Unknown result type (might be due to invalid IL or missing references)
			//IL_0157: Unknown result type (might be due to invalid IL or missing references)
			//IL_0197: Unknown result type (might be due to invalid IL or missing references)
			if ((Object)(object)light != (Object)null)
			{
				float num = (disableGlow ? 0f : (Intensity * Settings.ExfilLightIntensity.Value));
				((Behaviour)light).enabled = num > 0.001f;
				light.intensity = num;
				light.shadows = (LightShadows)0;
			}
			if ((Object)(object)typeText != (Object)null)
			{
				((Graphic)typeText).color = new Color(color.r, color.g, color.b, Intensity);
			}
			if ((Object)(object)nameText != (Object)null)
			{
				((Graphic)nameText).color = new Color(textColor.r, textColor.g, textColor.b, Intensity);
			}
			if ((Object)(object)descriptionText != (Object)null)
			{
				((Graphic)descriptionText).color = new Color(textColor.r, textColor.g, textColor.b, Intensity);
			}
			if ((Object)(object)distanceText != (Object)null)
			{
				((Graphic)distanceText).color = new Color(color.r, color.g, color.b, Intensity);
			}
		}

		private static bool HasUnmetRequirements(ExfiltrationPoint point)
		{
			//IL_003d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0043: Invalid comparison between Unknown and I4
			if ((Object)(object)point == (Object)null || (Object)(object)SenseController.Player == (Object)null)
			{
				return false;
			}
			try
			{
				if (!point.HasRequirements)
				{
					return false;
				}
				return !point.HasMetRequirements(SenseController.Player.ProfileId);
			}
			catch
			{
				return (int)point.Status == 2;
			}
		}

		private void NVGChanged()
		{
			disableGlow = SenseHelper.IsNightVisionActive(SenseController.Player);
			if (!starting)
			{
				UpdateIntensity(Intensity);
			}
		}
	}
	public class SenseItem : SenseConstructor
	{
		private ObservedLootItem observedLootItem;

		private string type;

		private Il2CppSystem.Action<RemoveItemEventArgs> _removeItemHandler;

		public SenseItemType senseItemType;

		public SenseItem(GameObject root)
			: base(root)
		{
		}

		public override void SetSense(ObservedLootItem ObservedLootItem)
		{
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0012: Unknown result type (might be due to invalid IL or missing references)
			//IL_0669: Unknown result type (might be due to invalid IL or missing references)
			//IL_066e: Unknown result type (might be due to invalid IL or missing references)
			//IL_06b5: Unknown result type (might be due to invalid IL or missing references)
			//IL_06ba: Unknown result type (might be due to invalid IL or missing references)
			//IL_0701: Unknown result type (might be due to invalid IL or missing references)
			//IL_0706: Unknown result type (might be due to invalid IL or missing references)
			//IL_074d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0752: Unknown result type (might be due to invalid IL or missing references)
			//IL_0799: Unknown result type (might be due to invalid IL or missing references)
			//IL_079e: Unknown result type (might be due to invalid IL or missing references)
			//IL_07e5: Unknown result type (might be due to invalid IL or missing references)
			//IL_07ea: Unknown result type (might be due to invalid IL or missing references)
			//IL_0831: Unknown result type (might be due to invalid IL or missing references)
			//IL_0836: Unknown result type (might be due to invalid IL or missing references)
			//IL_087d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0882: Unknown result type (might be due to invalid IL or missing references)
			//IL_08c9: Unknown result type (might be due to invalid IL or missing references)
			//IL_08ce: Unknown result type (might be due to invalid IL or missing references)
			//IL_0915: Unknown result type (might be due to invalid IL or missing references)
			//IL_091a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0961: Unknown result type (might be due to invalid IL or missing references)
			//IL_0966: Unknown result type (might be due to invalid IL or missing references)
			//IL_09ad: Unknown result type (might be due to invalid IL or missing references)
			//IL_09b2: Unknown result type (might be due to invalid IL or missing references)
			//IL_09f9: Unknown result type (might be due to invalid IL or missing references)
			//IL_09fe: Unknown result type (might be due to invalid IL or missing references)
			//IL_0a45: Unknown result type (might be due to invalid IL or missing references)
			//IL_0a4a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0a91: Unknown result type (might be due to invalid IL or missing references)
			//IL_0a96: Unknown result type (might be due to invalid IL or missing references)
			//IL_0add: Unknown result type (might be due to invalid IL or missing references)
			//IL_0ae2: Unknown result type (might be due to invalid IL or missing references)
			//IL_0b29: Unknown result type (might be due to invalid IL or missing references)
			//IL_0b2e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0b75: Unknown result type (might be due to invalid IL or missing references)
			//IL_0b7a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0bc1: Unknown result type (might be due to invalid IL or missing references)
			//IL_0bc6: Unknown result type (might be due to invalid IL or missing references)
			//IL_0c0d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0c12: Unknown result type (might be due to invalid IL or missing references)
			//IL_0c59: Unknown result type (might be due to invalid IL or missing references)
			//IL_0c5e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0ca5: Unknown result type (might be due to invalid IL or missing references)
			//IL_0caa: Unknown result type (might be due to invalid IL or missing references)
			//IL_0cf1: Unknown result type (might be due to invalid IL or missing references)
			//IL_0cf6: Unknown result type (might be due to invalid IL or missing references)
			//IL_0d3d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0d42: Unknown result type (might be due to invalid IL or missing references)
			//IL_0d89: Unknown result type (might be due to invalid IL or missing references)
			//IL_0d8e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0dd5: Unknown result type (might be due to invalid IL or missing references)
			//IL_0dda: Unknown result type (might be due to invalid IL or missing references)
			//IL_0e21: Unknown result type (might be due to invalid IL or missing references)
			//IL_0e26: Unknown result type (might be due to invalid IL or missing references)
			//IL_0e6d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0e72: Unknown result type (might be due to invalid IL or missing references)
			//IL_0eb9: Unknown result type (might be due to invalid IL or missing references)
			//IL_0ebe: Unknown result type (might be due to invalid IL or missing references)
			//IL_0f05: Unknown result type (might be due to invalid IL or missing references)
			//IL_0f0a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0f51: Unknown result type (might be due to invalid IL or missing references)
			//IL_0f56: Unknown result type (might be due to invalid IL or missing references)
			//IL_0f9d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0fa2: Unknown result type (might be due to invalid IL or missing references)
			//IL_0fe9: Unknown result type (might be due to invalid IL or missing references)
			//IL_0fee: Unknown result type (might be due to invalid IL or missing references)
			//IL_1035: Unknown result type (might be due to invalid IL or missing references)
			//IL_103a: Unknown result type (might be due to invalid IL or missing references)
			//IL_1081: Unknown result type (might be due to invalid IL or missing references)
			//IL_1086: Unknown result type (might be due to invalid IL or missing references)
			//IL_10cd: Unknown result type (might be due to invalid IL or missing references)
			//IL_10d2: Unknown result type (might be due to invalid IL or missing references)
			//IL_1119: Unknown result type (might be due to invalid IL or missing references)
			//IL_111e: Unknown result type (might be due to invalid IL or missing references)
			//IL_1165: Unknown result type (might be due to invalid IL or missing references)
			//IL_116a: Unknown result type (might be due to invalid IL or missing references)
			//IL_11ae: Unknown result type (might be due to invalid IL or missing references)
			//IL_11b3: Unknown result type (might be due to invalid IL or missing references)
			//IL_1207: Unknown result type (might be due to invalid IL or missing references)
			//IL_120c: Unknown result type (might be due to invalid IL or missing references)
			//IL_046d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0472: Unknown result type (might be due to invalid IL or missing references)
			//IL_0419: Unknown result type (might be due to invalid IL or missing references)
			//IL_041e: Unknown result type (might be due to invalid IL or missing references)
			//IL_04c1: Unknown result type (might be due to invalid IL or missing references)
			//IL_04c6: Unknown result type (might be due to invalid IL or missing references)
			//IL_0371: Unknown result type (might be due to invalid IL or missing references)
			//IL_0376: Unknown result type (might be due to invalid IL or missing references)
			//IL_02c9: Unknown result type (might be due to invalid IL or missing references)
			//IL_02ce: Unknown result type (might be due to invalid IL or missing references)
			//IL_0275: Unknown result type (might be due to invalid IL or missing references)
			//IL_027a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0221: Unknown result type (might be due to invalid IL or missing references)
			//IL_0226: Unknown result type (might be due to invalid IL or missing references)
			//IL_031d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0322: Unknown result type (might be due to invalid IL or missing references)
			//IL_03c5: Unknown result type (might be due to invalid IL or missing references)
			//IL_03ca: Unknown result type (might be due to invalid IL or missing references)
			//IL_136e: Unknown result type (might be due to invalid IL or missing references)
			//IL_1373: Unknown result type (might be due to invalid IL or missing references)
			//IL_1378: Unknown result type (might be due to invalid IL or missing references)
			//IL_0512: Unknown result type (might be due to invalid IL or missing references)
			//IL_0517: Unknown result type (might be due to invalid IL or missing references)
			//IL_13c8: Unknown result type (might be due to invalid IL or missing references)
			//IL_1253: Unknown result type (might be due to invalid IL or missing references)
			//IL_1258: Unknown result type (might be due to invalid IL or missing references)
			//IL_140c: Unknown result type (might be due to invalid IL or missing references)
			//IL_1496: Unknown result type (might be due to invalid IL or missing references)
			//IL_12a7: Unknown result type (might be due to invalid IL or missing references)
			//IL_12ac: Unknown result type (might be due to invalid IL or missing references)
			//IL_134c: Unknown result type (might be due to invalid IL or missing references)
			//IL_1351: Unknown result type (might be due to invalid IL or missing references)
			//IL_130a: Unknown result type (might be due to invalid IL or missing references)
			//IL_130f: Unknown result type (might be due to invalid IL or missing references)
			//IL_151e: Unknown result type (might be due to invalid IL or missing references)
			//IL_165c: Unknown result type (might be due to invalid IL or missing references)
			//IL_16c9: Unknown result type (might be due to invalid IL or missing references)
			//IL_1585: Unknown result type (might be due to invalid IL or missing references)
			//IL_194c: Unknown result type (might be due to invalid IL or missing references)
			//IL_18e4: Unknown result type (might be due to invalid IL or missing references)
			//IL_18a8: Unknown result type (might be due to invalid IL or missing references)
			senseItemType = SenseItemType.All;
			color = Settings.ObservedLootItemColor.Value;
			observedLootItem = ObservedLootItem;
			if ((Object)(object)observedLootItem != (Object)null && ((Component)observedLootItem).gameObject.activeSelf && ((LootItem)observedLootItem).Item != null)
			{
				RepairableComponent val = default;
				if (((LootItem)observedLootItem).Item.TryGetItemComponent<RepairableComponent>(out val) && (int)val.Durability == 0)
				{
					senseWorld.CancelSense();
					return;
				}
				if (((LootItem)ObservedLootItem).ItemOwner != null)
				{
					_removeItemHandler = DelegateSupport.ConvertDelegate<Il2CppSystem.Action<RemoveItemEventArgs>>((System.Action<RemoveItemEventArgs>)RemoveLootItem);
					ItemController itemOwner = ((LootItem)ObservedLootItem).ItemOwner;
					itemOwner.RemoveItemEventField += _removeItemHandler;
				}
				Weapon val2 = ((Il2CppObjectBase)((LootItem)observedLootItem).Item).TryCast<Weapon>();
				if (val2 != null)
				{
					switch (val2.WeapClass)
					{
					case "assaultCarbine":
						senseItemType = SenseItemType.AssaultCarbines;
						color = Settings.AssaultCarbinesColor.Value;
						type = SenseHelper.Localized("5b5f78e986f77447ed5636b1", (EStringCase)0);
						break;
					case "assaultRifle":
						senseItemType = SenseItemType.AssaultRifles;
						color = Settings.AssaultRiflesColor.Value;
						type = SenseHelper.Localized("5b5f78fc86f77409407a7f90", (EStringCase)0);
						break;
					case "sniperRifle":
						senseItemType = SenseItemType.BoltActionRifles;
						color = Settings.BoltActionRiflesColor.Value;
						type = SenseHelper.Localized("5b5f798886f77447ed5636b5", (EStringCase)0);
						break;
					case "grenadeLauncher":
						senseItemType = SenseItemType.GrenadeLaunchers;
						color = Settings.GrenadeLaunchersColor.Value;
						type = SenseHelper.Localized("5b5f79d186f774093f2ed3c2", (EStringCase)0);
						break;
					case "machinegun":
						senseItemType = SenseItemType.MachineGuns;
						color = Settings.MachineGunsColor.Value;
						type = SenseHelper.Localized("5b5f79a486f77409407a7f94", (EStringCase)0);
						break;
					case "marksmanRifle":
						senseItemType = SenseItemType.MarksmanRifles;
						color = Settings.MarksmanRiflesColor.Value;
						type = SenseHelper.Localized("5b5f791486f774093f2ed3be", (EStringCase)0);
						break;
					case "pistol":
						senseItemType = SenseItemType.Pistols;
						color = Settings.PistolsColor.Value;
						type = SenseHelper.Localized("5b5f792486f77447ed5636b3", (EStringCase)0);
						break;
					case "smg":
						senseItemType = SenseItemType.SMGs;
						color = Settings.SMGsColor.Value;
						type = SenseHelper.Localized("5b5f796a86f774093f2ed3c0", (EStringCase)0);
						break;
					case "shotgun":
						senseItemType = SenseItemType.Shotguns;
						color = Settings.ShotgunsColor.Value;
						type = SenseHelper.Localized("5b5f794b86f77409407a7f92", (EStringCase)0);
						break;
					case "specialWeapon":
						senseItemType = SenseItemType.SpecialWeapons;
						color = Settings.SpecialWeaponsColor.Value;
						type = SenseHelper.Localized("5b5f79eb86f77447ed5636b7", (EStringCase)0);
						break;
					default:
						senseItemType = SenseItemTypes.Classify(((LootItem)observedLootItem).Item);
						break;
					}
				}
				else
				{
					senseItemType = SenseItemTypes.Classify(((LootItem)observedLootItem).Item);
				}
				switch (senseItemType)
				{
				case SenseItemType.All:
					color = Settings.ObservedLootItemColor.Value;
					type = SenseHelper.Localized("loot", (EStringCase)0);
					break;
				case SenseItemType.Others:
					color = Settings.OthersColor.Value;
					type = SenseHelper.Localized("5b47574386f77428ca22b2f4", (EStringCase)0);
					break;
				case SenseItemType.BuildingMaterials:
					color = Settings.BuildingMaterialsColor.Value;
					type = SenseHelper.Localized("5b47574386f77428ca22b2ee", (EStringCase)0);
					break;
				case SenseItemType.Electronics:
					color = Settings.ElectronicsColor.Value;
					type = SenseHelper.Localized("5b47574386f77428ca22b2ef", (EStringCase)0);
					break;
				case SenseItemType.EnergyElements:
					color = Settings.EnergyElementsColor.Value;
					type = SenseHelper.Localized("5b47574386f77428ca22b2ed", (EStringCase)0);
					break;
				case SenseItemType.FlammableMaterials:
					color = Settings.FlammableMaterialsColor.Value;
					type = SenseHelper.Localized("5b47574386f77428ca22b2f2", (EStringCase)0);
					break;
				case SenseItemType.HouseholdMaterials:
					color = Settings.HouseholdMaterialsColor.Value;
					type = SenseHelper.Localized("5b47574386f77428ca22b2f0", (EStringCase)0);
					break;
				case SenseItemType.MedicalSupplies:
					color = Settings.MedicalSuppliesColor.Value;
					type = SenseHelper.Localized("5b47574386f77428ca22b2f3", (EStringCase)0);
					break;
				case SenseItemType.Tools:
					color = Settings.ToolsColor.Value;
					type = SenseHelper.Localized("5b47574386f77428ca22b2f6", (EStringCase)0);
					break;
				case SenseItemType.Valuables:
					color = Settings.ValuablesColor.Value;
					type = SenseHelper.Localized("5b47574386f77428ca22b2f1", (EStringCase)0);
					break;
				case SenseItemType.Backpacks:
					color = Settings.BackpacksColor.Value;
					type = SenseHelper.Localized("5b5f6f6c86f774093f2ecf0b", (EStringCase)0);
					break;
				case SenseItemType.BodyArmor:
					color = Settings.BodyArmorColor.Value;
					type = SenseHelper.Localized("5b5f701386f774093f2ecf0f", (EStringCase)0);
					break;
				case SenseItemType.Eyewear:
					color = Settings.EyewearColor.Value;
					type = SenseHelper.Localized("5b47574386f77428ca22b331", (EStringCase)0);
					break;
				case SenseItemType.Facecovers:
					color = Settings.FacecoversColor.Value;
					type = SenseHelper.Localized("5b47574386f77428ca22b32f", (EStringCase)0);
					break;
				case SenseItemType.GearComponents:
					color = Settings.GearComponentsColor.Value;
					type = SenseHelper.Localized("5b5f704686f77447ec5d76d7", (EStringCase)0);
					break;
				case SenseItemType.Headgear:
					color = Settings.HeadgearColor.Value;
					type = SenseHelper.Localized("5b47574386f77428ca22b330", (EStringCase)0);
					break;
				case SenseItemType.Headsets:
					color = Settings.HeadsetsColor.Value;
					type = SenseHelper.Localized("5b5f6f3c86f774094242ef87", (EStringCase)0);
					break;
				case SenseItemType.SecureContainers:
					color = Settings.SecureContainersColor.Value;
					type = SenseHelper.Localized("5b5f6fd286f774093f2ecf0d", (EStringCase)0);
					break;
				case SenseItemType.StorageContainers:
					color = Settings.StorageContainersColor.Value;
					type = SenseHelper.Localized("5b5f6fa186f77409407a7eb7", (EStringCase)0);
					break;
				case SenseItemType.TacticalRigs:
					color = Settings.TacticalRigsColor.Value;
					type = SenseHelper.Localized("5b5f6f8786f77447ed563642", (EStringCase)0);
					break;
				case SenseItemType.FunctionalMods:
					color = Settings.FunctionalModsColor.Value;
					type = SenseHelper.Localized("5b5f71b386f774093f2ecf11", (EStringCase)0);
					break;
				case SenseItemType.GearMods:
					color = Settings.GearModsColor.Value;
					type = SenseHelper.Localized("5b5f750686f774093e6cb503", (EStringCase)0);
					break;
				case SenseItemType.VitalParts:
					color = Settings.VitalPartsColor.Value;
					type = SenseHelper.Localized("5b5f75b986f77447ec5d7710", (EStringCase)0);
					break;
				case SenseItemType.MeleeWeapons:
					color = Settings.MeleeWeaponsColor.Value;
					type = SenseHelper.Localized("5b5f7a0886f77409407a7f96", (EStringCase)0);
					break;
				case SenseItemType.Throwables:
					color = Settings.ThrowablesColor.Value;
					type = SenseHelper.Localized("5b5f7a2386f774093f2ed3c4", (EStringCase)0);
					break;
				case SenseItemType.AmmoPacks:
					color = Settings.AmmoPacksColor.Value;
					type = SenseHelper.Localized("5b47574386f77428ca22b33c", (EStringCase)0);
					break;
				case SenseItemType.Rounds:
					color = Settings.RoundsColor.Value;
					type = SenseHelper.Localized("5b47574386f77428ca22b33b", (EStringCase)0);
					break;
				case SenseItemType.Drinks:
					color = Settings.DrinksColor.Value;
					type = SenseHelper.Localized("5b47574386f77428ca22b335", (EStringCase)0);
					break;
				case SenseItemType.Food:
					color = Settings.FoodColor.Value;
					type = SenseHelper.Localized("5b47574386f77428ca22b336", (EStringCase)0);
					break;
				case SenseItemType.Injectors:
					color = Settings.InjectorsColor.Value;
					type = SenseHelper.Localized("5b47574386f77428ca22b33a", (EStringCase)0);
					break;
				case SenseItemType.InjuryTreatment:
					color = Settings.InjuryTreatmentColor.Value;
					type = SenseHelper.Localized("5b47574386f77428ca22b339", (EStringCase)0);
					break;
				case SenseItemType.Medkits:
					color = Settings.MedkitsColor.Value;
					type = SenseHelper.Localized("5b47574386f77428ca22b338", (EStringCase)0);
					break;
				case SenseItemType.Pills:
					color = Settings.PillsColor.Value;
					type = SenseHelper.Localized("5b47574386f77428ca22b337", (EStringCase)0);
					break;
				case SenseItemType.ElectronicKeys:
					color = Settings.ElectronicKeysColor.Value;
					type = SenseHelper.Localized("5c518ed586f774119a772aee", (EStringCase)0);
					break;
				case SenseItemType.MechanicalKeys:
					color = Settings.MechanicalKeysColor.Value;
					type = SenseHelper.Localized("5c518ec986f7743b68682ce2", (EStringCase)0);
					break;
				case SenseItemType.InfoItems:
					color = Settings.InfoItemsColor.Value;
					type = SenseHelper.Localized("5b47574386f77428ca22b341", (EStringCase)0);
					break;
				case SenseItemType.SpecialEquipment:
					color = Settings.SpecialEquipmentColor.Value;
					type = SenseHelper.Localized("5b47574386f77428ca22b345", (EStringCase)0);
					break;
				case SenseItemType.Maps:
					color = Settings.MapsColor.Value;
					type = SenseHelper.Localized("5b47574386f77428ca22b343", (EStringCase)0);
					break;
				case SenseItemType.Money:
					color = Settings.MoneyColor.Value;
					type = SenseHelper.Localized("5b5f78b786f77447ed5636af", (EStringCase)0);
					break;
				}
				if (((LootItem)observedLootItem).Item.QuestItem)
				{
					color = Settings.QuestItemsColor.Value;
				}
				if (Settings.EnableFlea.Value && !((LootItem)observedLootItem).Item.CanSellOnRagfair)
				{
					color = Settings.NonFleaItemsColor.Value;
				}
				EWishlistGroup val3 = default;
				if ((Object)(object)SenseController.Player != (Object)null && SenseController.Player.Profile != null && SenseController.Player.Profile.WishlistManager != null && SenseController.Player.Profile.WishlistManager.IsInWishlist(((LootItem)observedLootItem).Item.TemplateId, true, out val3))
				{
					color = Settings.WishListItemsColor.Value;
				}
				if (Settings.UseBackgroundColor.Value)
				{
					color = SenseHelper.ToColor(((LootItem)observedLootItem).Item.BackgroundColor);
				}
					if ((Object)(object)light != (Object)null)
				{
					light.color = new Color(color.r, color.g, color.b, 1f);
					light.intensity = 0f;
					light.range = Settings.LightRange.Value;
				}
				if ((Object)(object)typeText != (Object)null)
				{
					((TMP_Text)typeText).fontSize = 0.5f;
					((TMP_Text)typeText).text = type;
					((Graphic)typeText).color = new Color(color.r, color.g, color.b, 0f);
				}
				if (SenseController.inventoryControllerClass != null && !((ItemController)SenseController.inventoryControllerClass).Examined(((LootItem)observedLootItem).Item))
				{
					if ((Object)(object)nameText != (Object)null)
					{
						((TMP_Text)nameText).fontSize = 1f;
						((TMP_Text)nameText).text = "<b>???</b>";
						((Graphic)nameText).color = new Color(textColor.r, textColor.g, textColor.b, 0f);
					}
					if ((Object)(object)descriptionText != (Object)null)
					{
						((TMP_Text)descriptionText).text = "";
						((TMP_Text)descriptionText).fontSize = 0.75f;
						((Graphic)descriptionText).color = new Color(textColor.r, textColor.g, textColor.b, 0f);
					}
				}
				else
				{
					if ((Object)(object)nameText != (Object)null)
					{
						((TMP_Text)nameText).fontSize = 1f;
						string text = "<b>" + SenseHelper.ItemName(((LootItem)observedLootItem).Item) + "</b>";
						if (text.Count() > 16)
						{
							text = "<b>" + SenseHelper.ItemShortName(((LootItem)observedLootItem).Item) + "</b>";
						}
						if (((LootItem)observedLootItem).Item.StackObjectsCount > 1)
						{
							text = text + " (" + ((LootItem)observedLootItem).Item.StackObjectsCount + ")";
						}
						((TMP_Text)nameText).text = text;
						((Graphic)nameText).color = new Color(textColor.r, textColor.g, textColor.b, 0f);
					}
					if ((Object)(object)descriptionText != (Object)null)
					{
						FoodDrinkComponent val4 = default;
						if (((LootItem)observedLootItem).Item.TryGetItemComponent<FoodDrinkComponent>(out val4) && (int)val4.MaxResource > 1)
						{
							((TMP_Text)descriptionText).text = (int)val4.HpPercent + "/" + (int)val4.MaxResource;
						}
						KeyComponent val5 = default;
						if (((LootItem)observedLootItem).Item.TryGetItemComponent<KeyComponent>(out val5))
						{
							int maximumNumberOfUsage = val5.Template.MaximumNumberOfUsage;
							((TMP_Text)descriptionText).text = maximumNumberOfUsage - val5.NumberOfUsages + "/" + maximumNumberOfUsage;
						}
						MedKitComponent val6 = default;
						if (((LootItem)observedLootItem).Item.TryGetItemComponent<MedKitComponent>(out val6) && val6.MaxHpResource > 1)
						{
							((TMP_Text)descriptionText).text = (int)val6.HpResource + "/" + val6.MaxHpResource;
						}
						RepairableComponent val7 = default;
						if (((LootItem)observedLootItem).Item.TryGetItemComponent<RepairableComponent>(out val7))
						{
							((TMP_Text)descriptionText).text = (int)val7.Durability + "/" + (int)val7.MaxDurability;
						}
						Magazine val8 = ((Il2CppObjectBase)((LootItem)observedLootItem).Item).TryCast<Magazine>();
						if (val8 != null)
						{
							((TMP_Text)descriptionText).text = val8.Count + "/" + val8.MaxCount;
						}
						((TMP_Text)descriptionText).fontSize = 0.75f;
						((Graphic)descriptionText).color = new Color(textColor.r, textColor.g, textColor.b, 0f);
					}
				}
			}
			else if (senseWorld != null)
			{
				senseWorld.CancelSense();
			}
		}

		public override void UpdateIntensity(float Intensity)
		{
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
			//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
			//IL_013a: Unknown result type (might be due to invalid IL or missing references)
			float num = ((senseWorld != null && senseWorld.DisableGlow) ? 0f : (Settings.LightIntensity.Value * Intensity));
			SetLightActive(num > 0f, num);
			if ((Object)(object)typeText != (Object)null)
			{
				((Graphic)typeText).color = new Color(color.r, color.g, color.b, Intensity);
			}
			if ((Object)(object)nameText != (Object)null)
			{
				((Graphic)nameText).color = new Color(textColor.r, textColor.g, textColor.b, Intensity);
			}
			if ((Object)(object)descriptionText != (Object)null)
			{
				((Graphic)descriptionText).color = new Color(textColor.r, textColor.g, textColor.b, Intensity);
			}
		}

		public override void RemoveSense()
		{
			try
			{
				if (_removeItemHandler != null && (Object)(object)observedLootItem != (Object)null && ((LootItem)observedLootItem).ItemOwner != null)
				{
					ItemController itemOwner = ((LootItem)observedLootItem).ItemOwner;
					itemOwner.RemoveItemEventField -= _removeItemHandler;
				}
			}
			catch (Exception ex)
			{
				SensePlugin.Log.LogWarning((object)("[sense] item unsubscribe failed: " + ex.GetType().Name + ": " + ex.Message));
			}
			_removeItemHandler = null;
		}

		private void RemoveLootItem(RemoveItemEventArgs args)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Invalid comparison between Unknown and I4
			if ((int)((ItemEventArgs)args).Status == 1)
			{
				senseWorld.RemoveSense();
			}
		}
	}
	public static class SenseItemTypes
	{
		private static readonly Dictionary<string, SenseItemType> ParentIds = new Dictionary<string, SenseItemType>
		{
			["57864ada245977548638de91"] = SenseItemType.BuildingMaterials,
			["57864a66245977548f04a81f"] = SenseItemType.Electronics,
			["57864ee62459775490116fc1"] = SenseItemType.EnergyElements,
			["57864e4c24597754843f8723"] = SenseItemType.FlammableMaterials,
			["57864c322459775490116fbf"] = SenseItemType.HouseholdMaterials,
			["57864c8c245977548867e7f1"] = SenseItemType.MedicalSupplies,
			["57864bb7245977548b3b66c2"] = SenseItemType.Tools,
			["57864a3d24597754843f8721"] = SenseItemType.Valuables,
			["590c745b86f7743cc433c5f2"] = SenseItemType.Others,
			["5448e53e4bdc2d60728b4567"] = SenseItemType.Backpacks,
			["5448e54d4bdc2dcc718b4568"] = SenseItemType.BodyArmor,
			["5448e5724bdc2ddf718b4568"] = SenseItemType.Eyewear,
			["5a341c4686f77469e155819e"] = SenseItemType.Facecovers,
			["5a341c4086f77401f2541505"] = SenseItemType.Headgear,
			["57bef4c42459772e8d35a53b"] = SenseItemType.GearComponents,
			["5b3f15d486f77432d0509248"] = SenseItemType.GearComponents,
			["5645bcb74bdc2ded0b8b4578"] = SenseItemType.Headsets,
			["5448bf274bdc2dfc2f8b456a"] = SenseItemType.SecureContainers,
			["5795f317245977243854e041"] = SenseItemType.StorageContainers,
			["5448e5284bdc2dcb718b4567"] = SenseItemType.TacticalRigs,
			["550aa4154bdc2dd8348b456b"] = SenseItemType.FunctionalMods,
			["55802f3e4bdc2de7118b4584"] = SenseItemType.GearMods,
			["5a74651486f7744e73386dd1"] = SenseItemType.GearMods,
			["55802f4a4bdc2ddb688b4569"] = SenseItemType.VitalParts,
			["5447e1d04bdc2dff2f8b4567"] = SenseItemType.MeleeWeapons,
			["543be6564bdc2df4348b4568"] = SenseItemType.Throwables,
			["543be5cb4bdc2deb348b4568"] = SenseItemType.AmmoPacks,
			["5485a8684bdc2da71d8b4567"] = SenseItemType.Rounds,
			["5448e8d64bdc2dce718b4568"] = SenseItemType.Drinks,
			["5448e8d04bdc2ddf718b4569"] = SenseItemType.Food,
			["5448f3a64bdc2d60728b456a"] = SenseItemType.Injectors,
			["5448f3ac4bdc2dce718b4569"] = SenseItemType.InjuryTreatment,
			["5448f39d4bdc2d0a728b4568"] = SenseItemType.Medkits,
			["5448f3a14bdc2d27728b4569"] = SenseItemType.Pills,
			["5c164d2286f774194c5e69fa"] = SenseItemType.ElectronicKeys,
			["5c99f98d86f7745c314214b3"] = SenseItemType.MechanicalKeys,
			["5448ecbe4bdc2d60728b4568"] = SenseItemType.InfoItems,
			["5447e0e74bdc2d3c308b4567"] = SenseItemType.SpecialEquipment,
			["616eb7aea207f41933308f46"] = SenseItemType.SpecialEquipment,
			["61605ddea09d851a0a0c1bbc"] = SenseItemType.SpecialEquipment,
			["5f4fbaaca5573a5ac31db429"] = SenseItemType.SpecialEquipment,
			["567849dd4bdc2d150f8b456e"] = SenseItemType.Maps,
			["543be5dd4bdc2deb348b4569"] = SenseItemType.Money,
			["59f32bb586f774757e1e8442"] = SenseItemType.SpecialEquipment,
			["59f32c3b86f77472a31742f0"] = SenseItemType.SpecialEquipment
		};

		public static SenseItemType Classify(Item item)
		{
			if (item == null)
			{
				return SenseItemType.All;
			}
			SenseItemType senseItemType = Classify(Il2CppType.From(item.GetType()));
			if (senseItemType != SenseItemType.All)
			{
				return senseItemType;
			}
			return ClassifyByTemplate(item);
		}

		public static SenseItemType Classify(Il2CppSystem.Type itemType)
		{
			if (itemType == (Il2CppSystem.Type)null)
			{
				return SenseItemType.All;
			}
			foreach (KeyValuePair<string, SenseItemType> parentId in ParentIds)
			{
				if (TypeAssignable(parentId.Key, itemType))
				{
					return parentId.Value;
				}
			}
			return SenseItemType.All;
		}

		private static SenseItemType ClassifyByTemplate(Item item)
		{
			try
			{
				string stringTemplateId = item.StringTemplateId;
				if (!string.IsNullOrEmpty(stringTemplateId) && ParentIds.TryGetValue(stringTemplateId, out var value))
				{
					return value;
				}
				ItemTemplate val = item.Template;
				int num = 0;
				while (val != null && num++ < 16)
				{
					string text = val.StringId;
					if (string.IsNullOrEmpty(text))
					{
						try
						{
							text = (string)val._id;
						}
						catch
						{
							text = null;
						}
					}
					if (!string.IsNullOrEmpty(text) && ParentIds.TryGetValue(text, out var value2))
					{
						return value2;
					}
					val = val.Parent;
				}
			}
			catch
			{
			}
			return SenseItemType.All;
		}

		private static bool TypeAssignable(string templateId, Il2CppSystem.Type itemType)
		{
			try
			{
				Il2CppSystem.Collections.Generic.Dictionary<string, Il2CppSystem.Type> typeTable = JsonTypes.TypeTable;
				if (typeTable == null || !typeTable.ContainsKey(templateId))
				{
					return false;
				}
				Il2CppSystem.Type val = typeTable[templateId];
				return val != (Il2CppSystem.Type)null && val.IsAssignableFrom(itemType);
			}
			catch
			{
				return false;
			}
		}
	}
	public sealed class SenseWorld
	{
		public readonly GameObject Root;

		public readonly Transform RootTransform;

		public bool Lazy = true;

		public SenseWorldType SenseWorldType;

		public GameObject OwnerGameObject;

		public Collider OwnerCollider;

		public LocalPlayer SenseDeadPlayer;

		public int Id;

		public float Delay;

		public float LifeSpan;

		public bool Waiting;

		public bool WaitingRemoveSense;

		public bool UpdateIntensity;

		public bool Starting = true;

		public float Intensity;

		public bool DisableGlow;

		public bool Enabled;

		private float _delayRemaining;

		private GameObject senseConstructorGameObject;

		private SenseConstructor senseConstructor;

		public SenseConstructor Constructor
		{
			get
			{
				return senseConstructor;
			}
		}

		private Il2CppSystem.Action _nvgUnsubscribe;

		private static int _diagUnrecognisedLogged;

		private static int _diagDropLogged;

		public bool IsRemoved { get; private set; }

		public SenseWorld(GameObject root)
		{
			Root = root;
			RootTransform = root.transform;
		}

		public void Initialize()
		{
			DisableGlow = SenseHelper.IsNightVisionActive(SenseController.Player);
			Player player = SenseController.Player;
			Player.SlotObserver<NightVisionComponent> val = ((player != null) ? player.NightVisionObserver : null);
			if (val != null)
			{
				_nvgUnsubscribe = val.Changed.Subscribe(DelegateSupport.ConvertDelegate<Il2CppSystem.Action>((System.Action)NVGChanged));
			}
			Enabled = false;
			BeginDelay();
		}

		private void BeginDelay()
		{
			Waiting = true;
			_delayRemaining = Delay;
		}

		private void OnDelayElapsed()
		{
			//IL_02c5: Unknown result type (might be due to invalid IL or missing references)
			//IL_02cc: Expected Obj, but got Unknown
			//IL_03db: Unknown result type (might be due to invalid IL or missing references)
			//IL_03e2: Expected Obj, but got Unknown
			//IL_0488: Unknown result type (might be due to invalid IL or missing references)
			//IL_048f: Expected Obj, but got Unknown
			//IL_050e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0513: Unknown result type (might be due to invalid IL or missing references)
			//IL_0517: Unknown result type (might be due to invalid IL or missing references)
			//IL_052d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0532: Unknown result type (might be due to invalid IL or missing references)
			//IL_0536: Unknown result type (might be due to invalid IL or missing references)
			//IL_053b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0545: Unknown result type (might be due to invalid IL or missing references)
			//IL_054a: Unknown result type (might be due to invalid IL or missing references)
			//IL_054f: Unknown result type (might be due to invalid IL or missing references)
			//IL_056a: Unknown result type (might be due to invalid IL or missing references)
			//IL_056f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0573: Unknown result type (might be due to invalid IL or missing references)
			//IL_057d: Unknown result type (might be due to invalid IL or missing references)
			//IL_007b: Unknown result type (might be due to invalid IL or missing references)
			//IL_00af: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
			//IL_0114: Unknown result type (might be due to invalid IL or missing references)
			//IL_05c4: Unknown result type (might be due to invalid IL or missing references)
			//IL_05c9: Unknown result type (might be due to invalid IL or missing references)
			//IL_05ce: Unknown result type (might be due to invalid IL or missing references)
			//IL_05d6: Unknown result type (might be due to invalid IL or missing references)
			//IL_05ee: Unknown result type (might be due to invalid IL or missing references)
			//IL_0675: Unknown result type (might be due to invalid IL or missing references)
			//IL_067a: Unknown result type (might be due to invalid IL or missing references)
			//IL_067e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0694: Unknown result type (might be due to invalid IL or missing references)
			//IL_0699: Unknown result type (might be due to invalid IL or missing references)
			//IL_069d: Unknown result type (might be due to invalid IL or missing references)
			//IL_06a2: Unknown result type (might be due to invalid IL or missing references)
			//IL_06ac: Unknown result type (might be due to invalid IL or missing references)
			//IL_06b1: Unknown result type (might be due to invalid IL or missing references)
			//IL_06b6: Unknown result type (might be due to invalid IL or missing references)
			//IL_06d1: Unknown result type (might be due to invalid IL or missing references)
			//IL_06d6: Unknown result type (might be due to invalid IL or missing references)
			//IL_06da: Unknown result type (might be due to invalid IL or missing references)
			//IL_06e4: Unknown result type (might be due to invalid IL or missing references)
			//IL_021b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0225: Expected Obj, but got Unknown
			//IL_0247: Unknown result type (might be due to invalid IL or missing references)
			//IL_0256: Unknown result type (might be due to invalid IL or missing references)
			//IL_034f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0373: Unknown result type (might be due to invalid IL or missing references)
			if (WaitingRemoveSense)
			{
				RemoveSense();
				return;
			}
			if ((Object)(object)OwnerGameObject == (Object)null || !OwnerGameObject.activeSelf)
			{
				DiagnoseDrop(((Object)(object)OwnerGameObject == (Object)null) ? "owner is null" : "owner inactive");
				RemoveSense();
				return;
			}
			Bounds bounds;
			if (Starting)
			{
				if ((Object)(object)OwnerGameObject != (Object)null)
				{
					RootTransform.position = OwnerGameObject.transform.position;
				}
				if (HeightCheck())
				{
					DiagnoseDrop($"height y={RootTransform.position.y:F2} outside [{SenseController.Player.Position.y + Settings.MinHeight.Value:F2}, {SenseController.Player.Position.y + Settings.MaxHeight.Value:F2}]");
					RemoveSense();
					return;
				}
				if (senseConstructor != null)
				{
					Enabled = true;
					UpdateIntensity = true;
					try
					{
						senseConstructor.UpdateSense();
					}
					catch (Exception exReplay)
					{
						SensePlugin.Log.LogWarning((object)("[sense] replay refresh failed: " + exReplay.GetType().Name + ": " + exReplay.Message));
						RemoveSense();
						return;
					}
					switch (SenseWorldType)
					{
					case SenseWorldType.Item:
					case SenseWorldType.Container:
					{
						Transform rootTransformReplay = RootTransform;
						bounds = OwnerCollider.bounds;
						float xReplay = bounds.center.x;
						Collider ownerColliderReplay = OwnerCollider;
						bounds = OwnerCollider.bounds;
						float numReplay = ownerColliderReplay.ClosestPoint(bounds.center + Vector3.up * 10f).y + Settings.VerticalOffset.Value;
						bounds = OwnerCollider.bounds;
						rootTransformReplay.position = new Vector3(xReplay, numReplay, bounds.center.z);
						break;
					}
					case SenseWorldType.Drawer:
						if ((Object)(object)OwnerCollider != (Object)null)
						{
							BoxCollider val4Replay = ((Il2CppObjectBase)OwnerCollider).TryCast<BoxCollider>();
							if ((Object)(object)val4Replay != (Object)null)
							{
								Vector3 positionReplay = ((Component)OwnerCollider).transform.TransformPoint(val4Replay.center);
								RootTransform.position = positionReplay;
								RootTransform.rotation = ((Component)OwnerCollider).transform.rotation;
							}
						}
						break;
					case SenseWorldType.Deadbody:
						senseConstructor.UpdateSenseLocation();
						break;
					}
					Waiting = false;
					return;
				}
				ObservedLootItem val = null;
				LootableContainer val2 = null;
				if (Lazy)
				{
					val = FindComponent<ObservedLootItem>(OwnerGameObject);
					if ((Object)(object)val == (Object)null)
					{
						val2 = FindComponent<LootableContainer>(OwnerGameObject);
					}
					if ((Object)(object)val == (Object)null && (Object)(object)val2 == (Object)null)
					{
						RemoveSense();
						return;
					}
					if ((Object)(object)val != (Object)null && !Settings.EnableLooseLoot.Value)
					{
						RemoveSense();
						return;
					}
					if ((Object)(object)val2 != (Object)null && !Settings.EnableContainers.Value)
					{
						RemoveSense();
						return;
					}
					if ((Object)(object)val2 != (Object)null && !SenseContainer.TryPeekNonEmpty(val2))
					{
						RemoveSense();
						return;
					}
				}
				else if (SenseWorldType == SenseWorldType.Deadbody && !Settings.EnableBodies.Value)
				{
					RemoveSense();
					return;
				}
				Enabled = true;
				UpdateIntensity = true;
				senseConstructorGameObject = new GameObject("Constructor");
				senseConstructorGameObject.transform.SetParent(RootTransform, false);
				senseConstructorGameObject.transform.localScale = Vector3.one * Settings.Size.Value;
				bool flag = default;
				if (Lazy)
				{
					if ((Object)(object)val != (Object)null)
					{
						SenseWorldType = SenseWorldType.Item;
						SenseItem senseItem = new SenseItem(senseConstructorGameObject);
						senseConstructor = senseItem;
						senseConstructor.senseWorld = this;
						try
						{
							senseConstructor.Construct();
							senseConstructor.SetSense(val);
						}
						catch (Exception ex)
						{
							ManualLogSource log = SensePlugin.Log;
							BepInExWarningLogInterpolatedStringHandler val3 = new BepInExWarningLogInterpolatedStringHandler(33, 2, out flag);
							if (flag)
							{
								((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("[sense] item Construct failed: ");
								((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(ex.GetType().Name);
								((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(": ");
								((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(ex.Message);
							}
							log.LogWarning(val3);
							RemoveSense();
							return;
						}
					}
					else
					{
						try
						{
							if (val2.Template == "578f87b7245977356274f2cd")
							{
								SenseWorldType = SenseWorldType.Drawer;
								senseConstructorGameObject.transform.localPosition = new Vector3(-0.08f, 0.05f, 0f);
								senseConstructorGameObject.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
							}
							else
							{
								SenseWorldType = SenseWorldType.Container;
							}
						}
						catch
						{
							SenseWorldType = SenseWorldType.Container;
						}
						SenseContainer senseContainer = new SenseContainer(senseConstructorGameObject);
						senseConstructor = senseContainer;
						senseConstructor.senseWorld = this;
						try
						{
							senseConstructor.Construct();
							senseConstructor.SetSense(val2);
						}
						catch (Exception ex2)
						{
							ManualLogSource log2 = SensePlugin.Log;
							BepInExWarningLogInterpolatedStringHandler val3 = new BepInExWarningLogInterpolatedStringHandler(38, 2, out flag);
							if (flag)
							{
								((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("[sense] container Construct failed: ");
								((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(ex2.GetType().Name);
								((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(": ");
								((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(ex2.Message);
							}
							log2.LogWarning(val3);
							RemoveSense();
							return;
						}
					}
				}
				else if (SenseWorldType == SenseWorldType.Deadbody)
				{
					SenseDeadPlayerView senseDeadPlayerView = new SenseDeadPlayerView(senseConstructorGameObject);
					senseConstructor = senseDeadPlayerView;
					senseConstructor.senseWorld = this;
					try
					{
						senseConstructor.Construct();
						senseConstructor.SetSense(SenseDeadPlayer);
					}
					catch (Exception ex3)
					{
						ManualLogSource log3 = SensePlugin.Log;
						BepInExWarningLogInterpolatedStringHandler val3 = new BepInExWarningLogInterpolatedStringHandler(35, 2, out flag);
						if (flag)
						{
							((BepInExLogInterpolatedStringHandler)val3).AppendLiteral("[sense] corpse Construct failed: ");
							((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(ex3.GetType().Name);
							((BepInExLogInterpolatedStringHandler)val3).AppendLiteral(": ");
							((BepInExLogInterpolatedStringHandler)val3).AppendFormatted<string>(ex3.Message);
						}
						log3.LogWarning(val3);
						RemoveSense();
						return;
					}
				}
				switch (SenseWorldType)
				{
				case SenseWorldType.Item:
				case SenseWorldType.Container:
				{
					Transform rootTransform = RootTransform;
					bounds = OwnerCollider.bounds;
					float x = bounds.center.x;
					Collider ownerCollider = OwnerCollider;
					bounds = OwnerCollider.bounds;
					float num = ownerCollider.ClosestPoint(bounds.center + Vector3.up * 10f).y + Settings.VerticalOffset.Value;
					bounds = OwnerCollider.bounds;
					rootTransform.position = new Vector3(x, num, bounds.center.z);
					break;
				}
				case SenseWorldType.Drawer:
					if ((Object)(object)OwnerCollider != (Object)null)
					{
						BoxCollider val4 = ((Il2CppObjectBase)OwnerCollider).TryCast<BoxCollider>();
						if ((Object)(object)val4 != (Object)null)
						{
							Vector3 position = ((Component)OwnerCollider).transform.TransformPoint(val4.center);
							RootTransform.position = position;
							RootTransform.rotation = ((Component)OwnerCollider).transform.rotation;
						}
					}
					break;
				case SenseWorldType.Deadbody:
					if (senseConstructor != null)
					{
						senseConstructor.UpdateSenseLocation();
					}
					break;
				}
			}
			else
			{
				LifeSpan = 0f;
				if (HeightCheck())
				{
					RemoveSense();
					return;
				}
				if (senseConstructor != null)
				{
					senseConstructor.UpdateSense();
				}
				switch (SenseWorldType)
				{
				case SenseWorldType.Item:
				{
					Transform rootTransform2 = RootTransform;
					bounds = OwnerCollider.bounds;
					float x2 = bounds.center.x;
					Collider ownerCollider2 = OwnerCollider;
					bounds = OwnerCollider.bounds;
					float num2 = ownerCollider2.ClosestPoint(bounds.center + Vector3.up * 10f).y + Settings.VerticalOffset.Value;
					bounds = OwnerCollider.bounds;
					rootTransform2.position = new Vector3(x2, num2, bounds.center.z);
					break;
				}
				case SenseWorldType.Deadbody:
					if (senseConstructor != null)
					{
						senseConstructor.UpdateSenseLocation();
					}
					break;
				}
			}
			Waiting = false;
		}

		public void RestartSense()
		{
			//IL_0022: Unknown result type (might be due to invalid IL or missing references)
			//IL_002d: Unknown result type (might be due to invalid IL or missing references)
			if (IsRemoved)
			{
				return;
			}
			// Already lit or currently lighting up: only extend the visible timer, never replay the
			// approach delay or the fade-in, otherwise a second double-tap makes the item glow again.
			if (Enabled)
			{
				LifeSpan = 0f;
				WaitingRemoveSense = false;
				if (!Starting)
				{
					if (UpdateIntensity)
					{
						// Was fading out: snap back to full brightness without a new fade-in.
						Intensity = 1f;
						UpdateIntensity = false;
						try
						{
							if (senseConstructor != null)
							{
								senseConstructor.UpdateIntensity(Intensity);
							}
						}
						catch (Exception ex)
						{
							SensePlugin.Log.LogWarning((object)("[sense] extend refresh failed: " + ex.GetType().Name + ": " + ex.Message));
						}
					}
					else if (Intensity < 1f)
					{
						Intensity = 1f;
						try
						{
							if (senseConstructor != null)
							{
								senseConstructor.UpdateIntensity(Intensity);
							}
						}
						catch (Exception ex)
						{
							SensePlugin.Log.LogWarning((object)("[sense] extend refresh failed: " + ex.GetType().Name + ": " + ex.Message));
						}
					}
				}
				return;
			}
			// Still queued behind the approach delay: leave it queued, it has not glowed yet.
			if (Waiting)
			{
				return;
			}
			LifeSpan = 0f;
			Intensity = 0f;
			UpdateIntensity = true;
			Starting = true;
			WaitingRemoveSense = false;
			Enabled = false;
			try
			{
				if (senseConstructor != null)
				{
					senseConstructor.UpdateIntensity(0f);
				}
			}
			catch (Exception ex)
			{
				SensePlugin.Log.LogWarning((object)("[sense] replay reset failed: " + ex.GetType().Name + ": " + ex.Message));
			}
			Delay = Vector3.Distance(SenseController.Player.Position, RootTransform.position) / Math.Max(0.01f, Settings.Speed.Value);
			BeginDelay();
		}

		public bool HeightCheck()
		{
			//IL_001e: Unknown result type (might be due to invalid IL or missing references)
			//IL_002d: Unknown result type (might be due to invalid IL or missing references)
			//IL_004a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0059: Unknown result type (might be due to invalid IL or missing references)
			SenseWorldType senseWorldType = SenseWorldType;
			if ((uint)senseWorldType <= 3u)
			{
				if ((Object)(object)SenseController.Player != (Object)null)
				{
					if (!(RootTransform.position.y < SenseController.Player.Position.y + Settings.MinHeight.Value))
					{
						return RootTransform.position.y > SenseController.Player.Position.y + Settings.MaxHeight.Value;
					}
					return true;
				}
				return false;
			}
			return false;
		}

		public void RemoveSense()
		{
			//IL_0036: Unknown result type (might be due to invalid IL or missing references)
			//IL_003c: Expected Obj, but got Unknown
			if (IsRemoved)
			{
				return;
			}
			IsRemoved = true;
			try
			{
				if (_nvgUnsubscribe != null)
				{
					try
					{
						_nvgUnsubscribe.Invoke();
					}
					catch (Exception ex)
					{
						SensePlugin.Log.LogWarning((object)("[sense] night-vision unsubscribe failed: " + ex.GetType().Name + ": " + ex.Message));
					}
					_nvgUnsubscribe = null;
				}
			}
			catch (Exception exNvg)
			{
				SensePlugin.Log.LogWarning((object)("[sense] night-vision release failed: " + exNvg.GetType().Name + ": " + exNvg.Message));
			}
			try
			{
				if (senseConstructor != null)
				{
					senseConstructor.RemoveSense();
				}
			}
			catch (Exception exCtor)
			{
				SensePlugin.Log.LogWarning((object)("[sense] constructor release failed: " + exCtor.GetType().Name + ": " + exCtor.Message));
			}
			try
			{
				SenseController.SenseWorlds.Remove(Id);
			}
			catch (Exception exDict)
			{
				SensePlugin.Log.LogWarning((object)("[sense] world unregister failed: " + exDict.GetType().Name + ": " + exDict.Message));
			}
			try
			{
				if ((Object)(object)Root != (Object)null)
				{
					Object.Destroy((Object)(object)Root);
				}
			}
			catch (Exception exRoot)
			{
				SensePlugin.Log.LogWarning((object)("[sense] root destroy failed: " + exRoot.GetType().Name + ": " + exRoot.Message));
			}
		}

		public void CancelSense()
		{
			UpdateIntensity = true;
			Starting = false;
		}

		public void Tick()
		{
			//IL_0163: Unknown result type (might be due to invalid IL or missing references)
			//IL_0173: Unknown result type (might be due to invalid IL or missing references)
			//IL_018c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0197: Unknown result type (might be due to invalid IL or missing references)
			//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
			if (Waiting)
			{
				_delayRemaining -= Time.deltaTime;
				if (_delayRemaining <= 0f)
				{
					if (!SenseController.TryConsumeConstructBudget())
					{
						_delayRemaining = 0f;
						return;
					}
					OnDelayElapsed();
				}
				if (IsRemoved)
				{
					return;
				}
			}
			if (!Enabled)
			{
				return;
			}
			if (senseConstructor is SenseContainer)
			{
				try
				{
					senseConstructor.UpdateSense();
				}
				catch (Exception ex)
				{
					SensePlugin.Log.LogWarning((object)("[sense] container refresh failed: " + ex.GetType().Name + ": " + ex.Message));
				}
			}

			if (UpdateIntensity)
			{
				if (Starting)
				{
					Intensity += Settings.IntensitySpeed.Value * Time.deltaTime;
					if (Intensity >= 1f)
					{
						UpdateIntensity = false;
						Starting = false;
					}
				}
				else
				{
					Intensity -= Settings.IntensitySpeed.Value * Time.deltaTime;
					if (Intensity <= 0f)
					{
						if (Waiting)
						{
							WaitingRemoveSense = true;
						}
						else
						{
							RemoveSense();
						}
						return;
					}
				}
				if (senseConstructor != null)
				{
					senseConstructor.UpdateIntensity(Intensity);
				}
			}
			else if (!Starting && !Waiting)
			{
				LifeSpan += Time.deltaTime;
				if (LifeSpan > Settings.Duration.Value)
				{
					UpdateIntensity = true;
				}
			}
			if ((Object)(object)Camera.main != (Object)null)
			{
				SenseWorldType senseWorldType = SenseWorldType;
				if ((uint)senseWorldType > 2u)
				{
					_ = 3;
					return;
				}
				RootTransform.rotation = ((Component)Camera.main).transform.rotation;
				RootTransform.localScale = Vector3.one * Mathf.Min(Settings.SizeClamp.Value, Vector3.Distance(((Component)Camera.main).transform.position, RootTransform.position));
			}
		}

		private static T FindComponent<T>(GameObject host) where T : Object
		{
			if ((Object)(object)host == (Object)null)
			{
				return default;
			}
			Component component = host.GetComponent(Il2CppType.Of<T>());
			if ((Object)(object)component != (Object)null)
			{
				return ((Il2CppObjectBase)component).TryCast<T>();
			}
			Component componentInParent = host.GetComponentInParent(Il2CppType.Of<T>());
			if (!((Object)(object)componentInParent == (Object)null))
			{
				return ((Il2CppObjectBase)componentInParent).TryCast<T>();
			}
			return default;
		}

		private void DiagnoseDrop(string reason)
		{
			//IL_0041: Unknown result type (might be due to invalid IL or missing references)
			//IL_0047: Expected Obj, but got Unknown
			if (_diagDropLogged < 20)
			{
				_diagDropLogged++;
				string text = (((Object)(object)OwnerGameObject != (Object)null) ? ((Object)OwnerGameObject).name : "<null>");
				ManualLogSource log = SensePlugin.Log;
				bool flag = default;
				BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(19, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("[diag] dropped '");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(text);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("': ");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(reason);
				}
				log.LogInfo(val);
			}
		}

		private void DiagnoseUnrecognised()
		{
			//IL_0142: Unknown result type (might be due to invalid IL or missing references)
			//IL_0149: Expected Obj, but got Unknown
			//IL_007f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0086: Expected Obj, but got Unknown
			if (_diagUnrecognisedLogged >= 12)
			{
				return;
			}
			_diagUnrecognisedLogged++;
			bool flag = default;
			try
			{
				List<string> list = new List<string>();
				foreach (Component component in OwnerGameObject.GetComponents<Component>())
				{
					if ((Object)(object)component != (Object)null)
					{
						list.Add(component.GetType().Name);
					}
				}
				Transform parent = OwnerGameObject.transform.parent;
				ManualLogSource log = SensePlugin.Log;
				BepInExInfoLogInterpolatedStringHandler val = new BepInExInfoLogInterpolatedStringHandler(53, 4, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("[diag] unrecognised '");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(((Object)OwnerGameObject).name);
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("' layer=");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(LayerMask.LayerToName(OwnerGameObject.layer));
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral(" ");
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("parent='");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(((Object)(object)parent != (Object)null) ? ((Object)parent).name : "<none>");
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("' components=[");
					((BepInExLogInterpolatedStringHandler)val).AppendFormatted<string>(string.Join(", ", list));
					((BepInExLogInterpolatedStringHandler)val).AppendLiteral("]");
				}
				log.LogInfo(val);
			}
			catch (Exception ex)
			{
				ManualLogSource log2 = SensePlugin.Log;
				BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(32, 2, out flag);
				if (flag)
				{
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("[diag] component dump failed: ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex.GetType().Name);
					((BepInExLogInterpolatedStringHandler)val2).AppendLiteral(": ");
					((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex.Message);
				}
				log2.LogWarning(val2);
			}
		}

		private void NVGChanged()
		{
			DisableGlow = SenseHelper.IsNightVisionActive(SenseController.Player);
			if (senseConstructor != null && !Starting)
			{
				senseConstructor.UpdateIntensity(Intensity);
			}
		}
	}
}

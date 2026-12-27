"""EVS structural and first-upload checks; final publication requires the real Workshop identity."""
import argparse
import json
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET
from bootstrap_shared import blob_sha
from publication_contract import audit_release_version

ROOT = Path(__file__).resolve().parents[1]
DS_PIN = "56dff19095ba719e3a43718a3c63a7dfd52f1a46"
# The authored core test manifest is historical evidence, not a publication manifest.
CORE_EVIDENCE_DS_PIN = "bf5a1e552604c883cf4e6bd21d1f5008b229817b"


def authority_key(data, key):
    # Accept the two native serializer layouts for these root keys only.
    # This is a structural check, not a general HJSON semantic comparator.
    if re.search(r"(?m)^Authority\." + re.escape(key) + r":\s*\S", data):
        return True
    match = re.search(r"(?ms)^Authority:\s*\{\s*\n(.*?)^\}", data)
    return bool(match and re.search(r"(?m)^\s+" + re.escape(key) + r":\s*\S", match.group(1)))


def source_labels(data, lang):
    # Native HJSON may retain or remove optional quotes around these values.
    label, vanilla = ("Source Mod:", "Terraria") if lang == "en-US" else ("所属模组：", "泰拉瑞亚")
    def scalar(key, value):
        choices = re.escape(value) + "|" + re.escape(json.dumps(value, ensure_ascii=False))
        return bool(re.search(r"(?m)^[ \t]*" + key + r":[ \t]*(?:" + choices + r")[ \t]*$", data))
    return scalar("SourceMod", label) and scalar("VanillaSource", vanilla)


def check(root, allow_unbootstrapped=False, final=False, prepublication_package=None):
    errors = []
    def require(ok, message):
        print(("PASS " if ok else "FAIL ") + message)
        if not ok:
            errors.append(message)
    lock = json.loads((root / "docs/shared_baseline.json").read_text(encoding="utf-8"))
    require(lock["files"]["docs/development_standard.md"] == DS_PIN, "Canonical DS pin")
    for rel, sha in lock["files"].items():
        p = root / rel
        if not p.exists() and allow_unbootstrapped:
            print("PENDING " + rel + " (run bootstrap_shared.py)")
        else:
            require(p.is_file() and blob_sha(p.read_bytes()) == sha, "Shared blob " + rel)
    for rel, sha in {".editorconfig":"3f3a60fd42240fe0e4db815f7dedb777423e2b18", ".gitattributes":"0328a51ac8bc2b9dc344ca67de3a5d532163b538", ".gitignore":"c73b64f16fc7fb5c28a2bf4d2072d949acd454e5", "LICENSE":"30e6d78a4bcc5ad43347bbde95934498b9d13085"}.items():
        require(blob_sha((root / rel).read_bytes()) == sha, "Shared root " + rel)
    build = dict(line.split(" = ", 1) for line in (root / "build.txt").read_text(encoding="utf-8").splitlines() if " = " in line)
    name = build["displayName"]
    require(build.get("side") == "Both" and audit_release_version(build, "EquipmentVanitySwitch", final), "Tracked build version / final release target and side")
    require(build.get("homepage") == "https://github.com/AnakinHuang/EquipmentVanitySwitch", "Repository identity")
    require(len(re.sub(r"\[c/[0-9A-Fa-f]{6}:([^\]]*)\]", r"\1", name).encode("utf-8")) < 128, "Clean bilingual title length")
    for lang in ("en-US", "zh-Hans"):
        p = root / f"Localization/Config/{lang}_Mods.EquipmentVanitySwitch.hjson"
        data = p.read_text(encoding="utf-8")
        require(data.splitlines()[0] == 'DisplayName: "' + name + '"', "Root localized title " + lang)
        require(all(key in data for key in ("EVSClientConfig:", "EVSServerConfig:", "ShowWelcomeMessage:", "RestrictServerConfigChanges:", "ServerSettings:", "UnlimitedNativeAccessorySlots:", "ShowSourceMod:", "SetTooltip:", "VanitySetBonus:", "ModCallbacksAllowed:", "ModCallbacksDisabled:", "ModCallbacksHint:", "SourceMod:", "VanillaSource:", "Welcome:")) and authority_key(data, "HostOnly"), "Shared foundation and vanity-set tooltip localization " + lang)
    proj = ET.parse(root / "EquipmentVanitySwitch.csproj").getroot()
    require(proj.find("Import").get("Project") == "..\\tModLoader.targets", "Native project import")
    cs = (root / "EquipmentVanitySwitch.cs").read_text(encoding="utf-8")
    require(all(name in cs for name in ("GetServerConfigGuestEditV1", "GetStatisticsApiVersion",
            "GetStatisticsRowsV1", "GetHudApiVersion", "GetHudSurfaceIdsV1", "GetHudStateV1")),
            "Scoped authority capability and statistics/HUD V1")
    client = (root / "Common/EVSClientConfig.cs").read_text(encoding="utf-8")
    invisible_player = (root / "Common/Vanity/InvisibleAppearancePlayer.cs").read_text(encoding="utf-8")
    invisible_policy = (root / "Common/Vanity/InvisibleAppearancePolicy.cs").read_text(encoding="utf-8")
    invisible_system = (root / "Common/Vanity/InvisibleAppearanceSystem.cs").read_text(encoding="utf-8")
    outline = (root / "Common/Vanity/InvisibleOutline.cs").read_text(encoding="utf-8")
    mask = (root / "Common/Vanity/InvisibleOutlineMask.cs").read_text(encoding="utf-8")
    qot = (root / "Common/Vanity/InvisibleAppearanceCompatibility.cs").read_text(encoding="utf-8")
    require(all(token in invisible_player for token in (
        "override void TransformDrawData", "DrawDataCache", "i < count", "LayerFactor", "cache[i] = item",
        "info.headOnlyRender", "info.shadow != 0f", "InvisibleOutline.TryAppend")) and
        invisible_player.index("int count = cache.Count") < invisible_player.index("InvisibleOutline.TryAppend") and
        "cache.Add(new DrawData(edge" in outline and ".Insert" not in invisible_player + outline,
        "Preserve original layer indices and append a separate edge")
    require(all("TextureAssets." + name in outline for name in (
        "Players", "PlayerHair", "PlayerHairAlt", "ArmorHead", "ArmorBody", "ArmorBodyComposite",
        "ArmorArm", "FemaleBody", "ArmorLeg", "AccShoes", "Wings")) and
        not any("TextureAssets." + name in outline for name in ("Projectile", "Extra", "GlowMask")) and
        "silhouette.Clear()" in outline and "CollectSources(ref info, wings, weapon)" in outline and
        0 <= outline.find("!silhouette.Contains(item.texture)") < outline.find("GetAlpha(texture)"),
        "Only sample approved visual slots for the invisible outline")
    require("OutlineInvisibleWings { get; set; } = true;" in client and
            "[DefaultValue(false)]" in client.split("public bool OutlineInvisibleWings", 1)[1].split("public bool OutlineInvisibleWeapon", 1)[0] and
            "GetInvisibleOutlinePartsV1" in invisible_system and
            all(t in outline for t in ("if (wings)", "player.wings == rebirthSlot", "WingsofRebirth_Wings_Real",
                "if (weapon && info.heldItem is { type: > 0, damage: > 0 } held)", "IncludeSlot(TextureAssets.Item, held.type)")),
            "Live outline options for wings, Wings of Rebirth and held weapons")
    require(all(token in invisible_system for token in (
        "if (!Main.dedServ)", "On_LegacyPlayerRenderer.DrawPlayerFull += DrawPlayerFull",
        "On_LegacyPlayerRenderer.DrawPlayerFull -= DrawPlayerFull",
        "ReferenceEquals(drawPlayer, Main.LocalPlayer)", "using var scope = new InvisibleDrawScope",
        "ref drawPlayer.invis", "ref player.Correction", "InvisibleAppearanceCompatibility.Reset()")) and
        all(token in invisible_policy for token in ("public void Dispose()", "invis = savedInvis",
            "correction = savedCorrection", "invis = false")),
        "Client-only draw scope restores exact incoming state")
    require("TryGetActiveOpacity" in invisible_system and "_actuallyInvis" in qot and
            "InvisibleTransparency" in qot and "player.TryGetModPlayer" in qot and
            "override void DrawEffects" in invisible_player and "a *= Correction" in invisible_player,
            "Only compensate active QoT in the floating-point effects pass")
    vortex = (root / "Common/Vanity/VortexDrawHook.cs").read_text(encoding="utf-8")
    anchor = (root / "Common/Vanity/VortexDrawAnchor.cs").read_text(encoding="utf-8")
    require(all(token in vortex for token in ("IL_PlayerDrawSet.BoringSetup_2 += Edit",
        "IL_PlayerDrawSet.BoringSetup_2 -= Edit", "VortexDrawAnchor.Find", "ReferenceEquals(owner, Main.LocalPlayer)",
        "info.shadow != 0f", "info.headOnlyRender")) and
        all(token in anchor for token in ('"setVortex"', '"stealth"', 'floor != 0.03', 'if (hit != -1)')),
        "Match the Vortex visual read and reject an ambiguous anchor")
    require("drawPlayer.vortexStealthActive" in invisible_system and "player.Vortex = previous" in invisible_system and
            "Correction > 0f || Vortex.Applied" in invisible_player and
            not re.search(r"\.(?:stealth|setVortex|vortexStealthActive|shroomiteStealth)\s*=(?!=)",
                          vortex + invisible_system + invisible_player),
            "Scoped Vortex and potion rendering without writing native stealth fields")
    require("inside[i] == 0" in mask and "BuildEdge()" in mask and "mask.BuildEdge()" in outline and
            "texture is RenderTarget2D" in outline and "MaxCachedPixels" in outline and
            "owned.Dispose" in outline and "OnWorldUnload()" in invisible_system and
            "InvisibleOutline.Release()" in invisible_system,
            "Hollow mask, bounded static sources and world cleanup")
    require("config.DebugMode" in invisible_player and "nextReport" in invisible_player and
            "[EVS][INVIS]" in invisible_player, "Opt-in throttled invisible appearance diagnostics")
    require(all(token in invisible_policy for token in (
        "DefaultOpacityPercent = 65", "OpacityStepPercent = 5", "Math.Clamp(percent, 0, 200)",
        "QotCorrection", "LayerFactor", "ScaleChannel", "ShouldReveal")),
        "Invisible appearance opacity and boost policy")
    project = (root / "docs/tests/InvisibleAppearancePolicyTests.csproj").read_text(encoding="utf-8")
    fixture = (root / "docs/tests/InvisibleAppearancePolicyTests.cs").read_text(encoding="utf-8")
    require("InvisibleAppearancePolicy.cs" in project and "InvisibleOutlineMask.cs" in project and
            "TestScopes();" in fixture and "TestMask();" in fixture and "TestVortex();" in fixture,
            "Actual-source opacity, scope and outline fixtures")
    require('VortexDrawAnchor.Find(code, "shroomiteStealth")' in vortex and
            "player.Shroomite = previousShroomite" in invisible_system and "Shroomite.Applied" in invisible_player and
            "TestShroomite();" in fixture and "RegisterInvisibleSelfV1" in invisible_system and
            "if (!InvisibleAppearanceSystem.DeferredToOtc)" in invisible_player,
            "Shroomite visual branch, scoped restoration and one final body renderer")
    require("EnableInvisibleSelf { get; set; } = true;" in client and
            client.index("public bool EnableInvisibleSelf") < client.index("public int InvisiblePlayerOpacity") and
            "otcControl?.Invoke() ??" in invisible_system and "otcControl = null;" in invisible_system and
            invisible_system.index("!ControlEnabled()") < invisible_system.index("var previous = player.Vortex"),
            "Master bypasses armor and potion paths before any temporary draw state")
    opacity_block = client[client.index("public bool ControlModSlotVanity"):client.index("public bool ShowInvisibleOutline")]
    require(all(token in opacity_block for token in (
        "InvisiblePlayerOpacity { get; set; } = 65;", "[DefaultValue(65)]", "[Range(0, 200)]", "[Increment(5)]")) and
        "ShowInvisibleOutline { get; set; } = true;" in client and "[ColorNoAlpha]" in client and
        "InvisibleOutlineColor { get; set; } = new(242, 154, 174, 255);" in client,
        "Invisible self appearance defaults and native color control")
    require("CustomModConfigItem(typeof(IntegerPrecisionElement))" in opacity_block and
            "nameof(EVSClientConfig.InvisiblePlayerOpacity)" in (root / "Common/UI/IntegerPrecisionElement.cs").read_text(encoding="utf-8") and
            "CustomModConfigItem(typeof(OutlineColorElement))" in client and
            "NativeIntegerPrecision.Attach" in (root / "Common/UI/OutlineColorElement.cs").read_text(encoding="utf-8") and
            "UI.OutlineColorElement)" in (root / "Common/Diagnostics/EquipmentDiagnostics.cs").read_text(encoding="utf-8"),
            "Native and LMC precision controls for body and RGB channels")
    for lang in ("en-US", "zh-Hans"):
        data = (root / f"Localization/Config/{lang}_Mods.EquipmentVanitySwitch.hjson").read_text(encoding="utf-8")
        require(all(key + ":" in data for key in (
            "EnableInvisibleSelf", "InvisiblePlayerOpacity", "ShowInvisibleOutline", "OutlineInvisibleWings", "OutlineInvisibleWeapon", "InvisibleOutlineColor")) and
            data.index("InvisiblePlayerOpacity:") < data.index("ShowStatusBuff:") and
            all(token in data.split("InvisiblePlayerOpacity:", 1)[1].split("ShowInvisibleOutline:", 1)[0]
                for token in ("65%", "0–200%", "5%", "100%")),
            "Invisible self appearance localization and Appearance section placement " + lang)
        palette = data.split("InvisibleOutlineColor:", 1)[-1].split("\n\t\t}", 1)[0]
        require("[c/F29AAE:#F29AAE]" in palette and "0–255" in palette,
                lang + ": character outline swatch and RGB range")
    server = (root / "Common/EVSServerConfig.cs").read_text(encoding="utf-8")
    welcome = (root / "Common/WelcomePlayer.cs").read_text(encoding="utf-8")
    require("ConfigScope.ClientSide" in client and "ShowWelcomeMessage { get; set; } = true" in client, "Local welcome default")
    require("ConfigScope.ServerSide" in server and "RestrictServerConfigChanges = true" in server and "AcceptClientChanges" in server, "Native server protection default")
    require(server.index('[Header("ServerSettings")]') < server.index("RestrictServerConfigChanges") < server.index('[Header("General")]'),
            "ServerSettings is the first dedicated server config section")
    require("OnEnterWorld" in welcome and "Mod.Version" in welcome and "Main.dedServ" in welcome, "Local entry and actual version")
    require((root / "Common/Vanity/VanitySlotKey.cs").is_file() and (root / "Common/Vanity/VanityPreferences.cs").is_file(), "VII-B1 pure slot/preference model")
    require((root / "docs/tests/VanitySlotPolicyTests.csproj").is_file() and (root / "docs/tests/VanitySlotPolicyTests.cs").is_file(), "Actual C# policy test project")
    require(proj.find("ItemGroup/Compile").get("Remove") == "docs/**/*.cs", "Exclude tests from mod project")
    require((root / "Common/Vanity/NativeVanitySlotIdentity.cs").is_file() and
            (root / "Common/Vanity/VanityPreferencePlayer.cs").is_file(), "VII-B2a native identity and character storage")
    require((root / "Common/Vanity/NativeVanityTarget.cs").is_file() and
            (root / "Common/Vanity/NativeVanitySlotBoundary.cs").is_file(), "VII-B2b native target and slot boundary")
    require(all((root / ("Common/Vanity/" + name + ".cs")).is_file() for name in
            ("ArmorVanityHooks", "NativeVanityIL", "NativeVanityButton", "VanityVisibilityRuntime", "VanityVisibilityPolicy")),
            "VII-B3a armor visibility source candidate")
    require("ControlFunctionalArmor { get; set; } = true" in client and "ControlArmorVanity { get; set; } = true" in client and "VisibilityControlState VisibilityControls" in client and 'JsonProperty("EnableVanityVisibility",' in client,
            "Armor visibility defaults")
    for lang in ("en-US", "zh-Hans"):
        data = (root / f"Localization/Config/{lang}_Mods.EquipmentVanitySwitch.hjson").read_text(encoding="utf-8")
        require(all(key in data for key in ("VisibilityControls:", "ControlFunctionalArmor:", "ControlArmorVanity:",
                "ArmorVisibility:", "FunctionalArmorVisibility:", "VanityVisibility:")) and
            ("Headers.Appearance:" in data or re.search(r"(?m)^\s*Appearance:\s*\"\[i:289\]", data)), "Armor visibility localization " + lang)
    require((root / "Common/Vanity/AccessoryVanityHooks.cs").is_file() and
            (root / "Common/Vanity/NativeVanityDye.cs").is_file() and
            "ControlAccessoryVanity { get; set; } = true" in client and "ControlModSlotVanity { get; set; } = true" in client,
            "VII-B3b accessory visibility source candidate and defaults")
    for lang in ("en-US", "zh-Hans"):
        data = (root / f"Localization/Config/{lang}_Mods.EquipmentVanitySwitch.hjson").read_text(encoding="utf-8")
        require(all(key in data for key in ("ControlAccessoryVanity:", "ControlModSlotVanity:",
                "AccessoryVisibility:")), "Accessory visibility localization " + lang)
    require((root / "Common/Vanity/VanityCosmeticSnapshot.cs").is_file() and
            (root / "Common/Vanity/VanityCosmeticSync.cs").is_file() and "HandlePacket" in cs,
            "VII-B3c bounded owner cosmetic protocol candidate")
    armor = (root / "Common/Vanity/ArmorVanityHooks.cs").read_text(encoding="utf-8")
    accessory = (root / "Common/Vanity/AccessoryVanityHooks.cs").read_text(encoding="utf-8")
    require("HatLocalRead" in armor and "Native functional/vanity hat index lifetime" in armor and
            "branch.OpCode = OpCodes.Brtrue" in armor and "Target(next) == join" in accessory,
            "VII-B3-r1 local-index hat and shared conflict join repair")
    require("FunctionalActive => Active && functionalInstalled && functionalDyesReady" in armor and
            all(token in armor for token in ("EditFunctionalInventory", "EditFunctionalEquip", "EditFunctionalHat",
                "UninstallFunctional", "functionalArmor: functional && slot >= 0 && slot < 3")),
            "Independent functional armor visibility extension")
    functional_inventory = armor.split("private static void EditFunctionalInventory", 1)[1]
    require('string[] names = { "OverrideHover", "LeftClick", "MouseHover" };' in functional_inventory and
            'VoidCall(i, "Terraria.UI.ItemSlot", "RightClick", false,' in functional_inventory and
            "if (rightClick.Length > 1) continue;" in functional_inventory and
            "input.AddRange(rightClick);" in functional_inventory,
            "Native functional armor input: three required sites, optional right click")
    slot_key = (root / "Common/Vanity/VanitySlotKey.cs").read_text(encoding="utf-8")
    preferences = (root / "Common/Vanity/VanityPreferences.cs").read_text(encoding="utf-8")
    protocol = (root / "Common/Vanity/VanityCosmeticSnapshot.cs").read_text(encoding="utf-8")
    require("NativePreferenceRowCount = 13" in slot_key and "FunctionalArmor" in slot_key and
            "SaveSchema = 2" in preferences and "LegacySaveSchema = 1" in preferences and
            "MaskForSchema(schema)" in preferences and "Schema = 2" in protocol,
            "Versioned functional armor cosmetic preferences and network mask")
    limit_editor = (root / "Common/UI/IntegerPrecisionElement.cs").read_text(encoding="utf-8")
    require(all(token in limit_editor for token in ("!config.UnlimitedNativeAccessorySlots",
            "!config.UnlimitedModAccessorySlots", "if (!Editable) return;", "if (editable()",
            "IgnoresMouseInteraction = !editable")), "Native accessory limits resist editing while inactive")
    arg_layout = (root / "Common/Vanity/NativeArgumentLayout.cs").read_text(encoding="utf-8")
    require("method.HasThis ? 1 : 0" in arg_layout and "NativeArgumentLayout.Read(il.Method, i)" in
            (root / "Common/Vanity/NativeVanityIL.cs").read_text(encoding="utf-8") and
            "NativeArgumentLayout.MatchesInstance(il.Method" in accessory and
            (root / "docs/native_argument_layout_tests.cs.txt").is_file(),
            "VII-B3-r2 physical argument mapping and actual Cecil fixture")
    require("WelcomeDelayTicks = 30" in welcome and "PlayerDisconnect()" in welcome and
            "[c/AAAAAA:- v" in welcome and "WelcomeLifecycle" in welcome, "Delayed multiline welcome")
    trace = (root / "Common/Vanity/VanityVisualTrace.cs").read_text(encoding="utf-8")
    require("MaxRows = 512" in trace and "Main.GameUpdateCount + 120UL" in trace and
            "ReferenceEquals(player, wearer)" in trace and "OnWorldUnload()" in trace and
            "ObserveCompatibility" in accessory and "c.Goto(compatibility, MoveType.After)" in accessory and
            "VanityVisualTrace.IsActive" in accessory,
            "Bounded explicit read-only visual contribution diagnostics")
    functional = (root / "Common/Functional/FunctionalAccessoryPolicy.cs").read_text(encoding="utf-8")
    eligibility = (root / "Common/Functional/NativeAccessoryEligibility.cs").read_text(encoding="utf-8")
    require("baselineComplete" in functional and "AntisocialCoverage" in functional and
            "OrderBy(c => c.Key.Kind).ThenBy(c => c.Order)" in functional and
            "CanAccessoryBeEquippedWith" not in eligibility and "CanEquipAccessory" not in eligibility and
            "if (!c.Accessory) requestedGrants &= ~AccessoryGrant.Prefix;" in functional and
            "AccessoryGrant.Functional" in functional and
            "c.Key.Kind == VanitySlotKind.Native && !c.DifficultyAllowed" in functional and
            "Same(" not in functional,
            "VII-C1 native-style accessory stacking and provider ownership policy")
    execute = (root / "Common/Functional/AccessoryExecution.cs").read_text(encoding="utf-8")
    grant_hooks = (root / "Common/Functional/NativeAccessoryGrantHooks.cs").read_text(encoding="utf-8")
    coverage = (root / "Common/Functional/FunctionalProviderCoverage.cs").read_text(encoding="utf-8")
    probe = (root / "docs/tests/FargoProbe.cs.txt").read_text(encoding="utf-8")
    require(all(term in grant_hooks for term in ("PlayerMethod(", "hook.IsApplied", "SuppressRepeatedEntry",
                "Native equipment phase order", "Functional owner-only visual/music tail")) and
            all(term not in grant_hooks + coverage for term in ("ModuleVersionId", "DetourManager.",
                "FargowiltasSouls", "EditPrefix", "new Version(", "extraKnown", ".Version.")) and
            grant_hooks.count("new ILHook(") == 4 and "IsScoped(player, current, expected)" in execute and
            all(term in coverage for term in ("SocialAccessories", "ModdedAccessorySlots", "SocialArmor",
                "ConfigScope.ServerSide", "GetInstance")) and
            all(term in probe for term in ("ItemID.Shackle", "PrefixID.Violent", "LatePrefix", "LateEquip",
                "NPC.downedMoonlord", "ExternalOwner", "EVS_EXPECT_RED")),
            "Native equipment chain, scoped duplicate prevention and version-independent provider coverage")
    dispatch = (root / "Common/Functional/NativeAccessoryGrantDispatcher.cs").read_text(encoding="utf-8")
    require("AccessoryExecutionResult.Reentrant" in execute and "finally { ClearScope(); }" in execute and
            all(name in grant_hooks for name in ("UpdateInfoAccessory", "UpdateEquip", "UpdateAccessory", "Functional owner-only visual/music tail")) and
            all(name in dispatch for name in ("GrantPrefixBenefits(item)", "GrantArmorBenefits(item)",
                "ApplyEquipFunctional(candidate.Item.Item, hide[candidate.Key])")) and
            "AccessoryGrant.Functional" in execute and
            "ApplyEquipVanity(" not in dispatch and "nameof(Player.ApplyEquipFunctional)" in grant_hooks and
            (root / "docs/tests/AccessoryExecutionTests.csproj").is_file(),
            "VII-C2 native grant boundaries and scoped execution")
    runtime = (root / "Common/Functional/FunctionalAccessoryRuntime.cs").read_text(encoding="utf-8")
    set_player = (root / "Common/Functional/FunctionalArmorSetPlayer.cs").read_text(encoding="utf-8")
    require(all(("public bool " + name + " = true;") in server for name in
            ("EnableFunctionalVanity", "EnableAccessoryEffects", "EnableAccessoryPrefixes", "EnableModEquipmentEffects", "EnableModSlotEffects")) and
            "List<ItemDefinition> ExcludedAccessories = new()" in server and
            "FunctionalAccessoryRuntime.Commit" in set_player and "FunctionalAccessoryRuntime.Observe" in grant_hooks and
            "ModdedIsSpecificItemSlotUnlockedAndUsable(type, player, true)" in runtime and
            "FunctionalProviderCoverage.TryRead" in runtime and "CheckCurrentHooks()" in runtime and
            "AccessoryOccupancy<Item>" in runtime and "baselineKnown" in runtime and
            "native-prefix-audit" in runtime and "item.prefix" in runtime and
            (root / "docs/tests/AccessoryOccupancyTests.csproj").is_file() and
            (root / "docs/native_functional_anchors_tests.cs.txt").is_file(),
            "VII-C3 native update dispatch and server effect policy")
    require(all(name in server for name in ("NativeAccessoryLimit", "UnlimitedNativeAccessorySlots",
            "ModAccessoryLimit", "UnlimitedModAccessorySlots", "AllowVanityWings", "AllowMultipleWings", "AllowVanityShoes",
            "pending.Options.LimitsValid")) and
            all(name in functional for name in ("LimitsValid", "HasBudget", "acceptedNative++", "acceptedMod++",
                "CategoryDisabled", "WingStackingDisabled", "LimitReached", "SampleWing", "existingWingActive", "AllowMultipleWings")) and
            "ContentSamples.ItemsByType.TryGetValue" in eligibility and
            "(!item.expertOnly || Main.expertMode)" in eligibility and "masterOnly" not in eligibility and
            "options.HasAvailableDomain" in runtime and "config.Options != captureOptions" in runtime and
            "baseline.Any(i => i.IsWing)" in runtime and "captureOptions.AllowMultipleWings" in runtime,
            "VII-C4 effective slot limits, category policy and accepted config boundary")
    for field in ("EnableFunctionalVanity", "EnableArmorBaseStats", "EnableArmorSpecialEffects",
                  "EnableArmorSetBonuses", "AllowVanityHead", "AllowVanityBody", "AllowVanityLegs",
                  "EnableAccessoryEffects", "EnableAccessoryPrefixes", "EnableModEquipmentEffects",
                  "EnableFullFunctionalityMode", "EnableModSlotEffects", "AllowVanityWings", "AllowVanityShoes",
                  "EnableArmorCases", "PocketStats", "PocketBaseDefense", "PocketSets", "ColumnStats",
                  "ColumnDefense", "ColumnSets", "UnlimitedNativeAccessorySlots", "UnlimitedModAccessorySlots",
                  "RestrictServerConfigChanges"):
        require(re.search(r"\[DefaultValue\(true\)\]\s*\[BackgroundColor\([^\]]+\)\]\s*public bool " + field + " = true;", server) is not None,
                field + " defaults on")
    require(re.search(r"\[DefaultValue\(1\)\](?:\s*\[[^\]]+\])*\s*public int ExtraArmorColumns = 1;", server) is not None,
            "One extra armor column by default")
    require('JsonProperty("FunctionalDefaults"' in server and "PreserveSavedChoices()" in server and
            (root / "docs/tests/DefaultSettingsProbe.cs.txt").is_file(), "Upgrade, reset and sync coverage")
    for field in ("AllowMultipleWings", "StackCalamityGloves", "RemoveCalamitySummonPenalty"):
        require(re.search(r"\[DefaultValue\(false\)\]\s*\[BackgroundColor\([^\]]+\)\]\s*public bool " + field + ";", server) is not None,
                field + " defaults off")
    require("bool AllowWings = true, bool AllowShoes = true" in functional and "bool AllowMultipleWings = false" in functional,
            "Accessory policy category defaults match config")
    require(server.index('[Header("EffectiveSlots")]') < server.index("public bool UnlimitedNativeAccessorySlots") <
            server.index('[Header("ModEffectiveSlots")]') < server.index("public bool EnableModSlotEffects") <
            server.index("public bool UnlimitedModAccessorySlots") < server.index('[Header("AccessoryCategories")]') <
            server.index("public bool AllowVanityWings"), "Native/Mod accessory domain and category section order")
    source_footer = (root / "Common/UI/SourceModTooltip.cs").read_text(encoding="utf-8")
    require(all(token in source_footer for token in ("SafeCaption", "source.DisplayName", "vanillaSource",
            "ChatManager.Regexes.Format", "HudTooltipText.AppendNativeLines", "StringComparison.Ordinal", "E3C989")),
            "Series owner footer and native item attribution")
    status = (root / "Common/Functional/AccessoryTooltipPolicy.cs").read_text(encoding="utf-8")
    hover = (root / "Common/Functional/FunctionalAccessoryTooltipGlobalItem.cs").read_text(encoding="utf-8")
    require(all(token in status for token in ("7DDC9B", "AAAAAA", "F0A66E", "FF6E6E",
            "VanitySlotKey", "ReferenceEquals", "currentTick - tick > 6")) and
            "tooltip.Publish" in runtime and "tooltip.Clear()" in runtime and
            "Math.Abs(slotContext)" in hover and "ReferenceEquals(inventory[index], original)" in hover and
            "client?.ShowSourceMod == true" in hover and "SourceModTooltip.Format(Mod, source," in hover and
            "AccessoryTooltip.SourceMod" in hover and "AccessoryTooltip.VanillaSource" in hover and
            'tooltips.Insert(0, new TooltipLine(Mod, "AccessorySlotState"' in hover and
            "GrantPrefixBenefits(" not in hover and "GrantArmorBenefits(" not in hover and
            "ApplyEquipFunctional(" not in hover and
            (root / "docs/tests/AccessoryTooltipPolicyTests.csproj").is_file(),
            "VII-F accessory slot status from completed local dispatch and native hover")
    wing_tests = (root / "docs/tests/FunctionalAccessoryPolicyTests.cs").read_text(encoding="utf-8")
    require("existingWingActive: true" in wing_tests and "existingWingActive: false" in wing_tests and
            "AllowMultipleWings" in wing_tests, "Wing effect priority OFF/ON policy fixtures")
    diagnostics = (root / "Common/Diagnostics/EquipmentDiagnostics.cs").read_text(encoding="utf-8")
    require("Accessory.MultipleWings" in diagnostics and "WingLimit" in diagnostics and
            "WingStackingDisabled" in diagnostics, "Wing setting and suppression diagnostics")
    accessory_sources = eligibility + functional + runtime + grant_hooks + dispatch + execute
    require(all(token not in accessory_sources for token in
            ("CanAccessoryBeEquippedWith", "CanEquipAccessory", "CanPlayerAcceptItem", "isEquipLocked")),
            "No extra native/Mod accessory mutual-exclusion or eligibility vetoes")
    for lang in ("en-US", "zh-Hans"):
        data = (root / f"Localization/Config/{lang}_Mods.EquipmentVanitySwitch.hjson").read_text(encoding="utf-8")
        require(all(key in data for key in ("EffectiveSlots:", "ModEffectiveSlots:", "AccessoryCategories:", "ServerSettings:", "UnlimitedNativeAccessorySlots:",
                "NativeAccessoryLimit:", "ModAccessoryLimit:", "UnlimitedModAccessorySlots:",
                "AllowVanityWings:", "AllowMultipleWings:", "AllowVanityShoes:")) and authority_key(data, "InvalidSlotLimits"),
            "VII-C4 bilingual effective-slot settings " + lang)
        server_loc = data[data.index("EVSServerConfig: {"):]
        expected_server_header = 'ServerSettings: "[i:327] Server settings"' if lang == "en-US" else 'ServerSettings: "[i:327] 服务端设置"'
        require(expected_server_header in server_loc and server_loc.index("ServerSettings:") < server_loc.index("General:"),
            lang + ": ServerSettings title, icon and first server header")
        require(server_loc.index("RestrictServerConfigChanges:") < server_loc.index("EnableFunctionalVanity:"),
            lang + ": server protection precedes feature settings")
        require("ServerSettings:" in server_loc and server_loc.index("ServerSettings:") < server_loc.index("General:"),
            lang + ": ServerSettings is the first server header")
    require(all((root / f"Common/Functional/{name}.cs").is_file() for name in
            ("FunctionalArmorPolicy", "ArmorPieceExecution", "NativeArmorPieceHooks", "FunctionalArmorRuntime")) and
            (root / "docs/tests/FunctionalArmorPolicyTests.csproj").is_file() and
            all(name in server for name in ("EnableArmorBaseStats", "EnableArmorSpecialEffects",
                "AllowVanityHead", "AllowVanityBody", "AllowVanityLegs", "ExcludedArmor")) and
            "NativeArmorPieceHooks.Edit(il)" in grant_hooks and "FunctionalArmorRuntime.Commit" in set_player,
            "VII-D1 armor piece candidate")
    for lang in ("en-US", "zh-Hans"):
        data = (root / f"Localization/Config/{lang}_Mods.EquipmentVanitySwitch.hjson").read_text(encoding="utf-8")
        require(all(key in data for key in ("ArmorEffects:", "EnableArmorBaseStats:",
            "EnableArmorSpecialEffects:", "AllowVanityHead:", "AllowVanityBody:", "AllowVanityLegs:",
            "ExcludedArmor:")), "VII-D1 bilingual settings " + lang)
    set_runtime = (root / "Common/Functional/FunctionalArmorSetRuntime.cs").read_text(encoding="utf-8")
    set_hooks = (root / "Common/Functional/NativeArmorSetHooks.cs").read_text(encoding="utf-8")
    def read(rel):
        p = root / rel
        return p.read_text(encoding="utf-8-sig") if p.is_file() else ""

    bonus_text = (root / "Common/Functional/ArmorBonusText.cs").read_text(encoding="utf-8")
    set_tooltip = (root / "Common/Functional/FunctionalArmorSetTooltipGlobalItem.cs").read_text(encoding="utf-8")
    tooltip_policy = (root / "Common/Functional/ArmorSetTooltipPolicy.cs").read_text(encoding="utf-8")
    client = (root / "Common/EVSClientConfig.cs").read_text(encoding="utf-8")
    set_player = (root / "Common/Functional/FunctionalArmorSetPlayer.cs").read_text(encoding="utf-8")
    armor_policy = (root / "Common/Functional/FunctionalArmorPolicy.cs").read_text(encoding="utf-8")
    piece_execution = (root / "Common/Functional/ArmorPieceExecution.cs").read_text(encoding="utf-8")
    require(all((root / f"Common/Functional/{name}.cs").is_file() for name in
            ("ArmorSetPolicy", "FunctionalArmorSetRuntime", "FunctionalArmorSetPlayer", "NativeArmorSetHooks")) and
            not (root / "Common/Functional/NativeSetGroupPolicy.cs").exists() and
            not (root / "Common/Functional/NativeArmorSetRegions.cs").exists() and
            (root / "docs/tests/ArmorSetPolicyTests.csproj").is_file() and
            (root / "docs/native_armor_set_anchors_tests.cs.txt").is_file() and
            "public bool ShowSourceMod { get; set; } = true;" in client and "TryGetTooltip" in set_runtime and
            "Main.GameUpdateCount - sample.Tick > 6" in set_runtime and
            "CurrentLoadoutIndex == sample.Loadout" in set_runtime and "!SameArmor(player, sample)" in set_runtime and
            "VanitySetBonus" in bonus_text and "VanitySetSourceMod" in set_tooltip and
            "ModCallbacksHint" in set_tooltip and 'SourceModTooltip.Format(Mod, source, L("SourceMod"), L("VanillaSource"))' in set_tooltip and
            "ModifyTooltips" in set_tooltip and "On_ItemSlot.MouseHover_ItemArray_int_int" in set_tooltip and
            "ReferenceEquals(item, hoveredClone)" in set_tooltip and
            "Main.HoverItem.social = false" in set_tooltip and "item.wornArmor" not in set_tooltip and
            "ShouldShowSourceMod" in tooltip_policy and
            "EnableArmorSetBonuses" in server and
            "player.UpdateArmorSets(player.whoAmI)" in set_runtime and "finally" in set_runtime and
            "armor[10] = ordinary[0]" in set_runtime and "armor[10] = vanity[0]" in set_runtime and
            "extraPassModCallbacks" in set_runtime and "new Hook(loader" in set_hooks and
            "FunctionalArmorSetRuntime.AroundLoader" in set_hooks and
            "PostUpdateEquips" in set_player and "FunctionalArmorSetRuntime.PostUpdateEquips(Player)" in set_player and
            "Conflicts(" not in armor_policy and ".Conflicts(" not in piece_execution,
            "VII-D2 Antisocial-style native second pass and independent armor rows")
    progress = read("Common/Functional/NativeSetProgress.cs")
    require(set_runtime.count("RunExtraSet(player);") == 2 and
            set_runtime.count("player.UpdateArmorSets(player.whoAmI)") == 1 and
            "new NativeSetProgress(Player)" in set_player and "SetProgress.Finish(Player)" in set_player and
            "player.setVortex && vortex && !player.mount.Active" in progress and
            "player.setVortex = " not in progress and "player.stealth =" not in progress and
            "socialHook?.Dispose()" in set_hooks and "ArmorSetFrameworkBridge.Active" in set_hooks and
            "player.KeyDoubleTap(key)" in read("docs/tests/ArmorCaseProbe.cs.txt"),
            "Supplemental sets preserve native abilities without granting or toggling inputs")
    calamity = (root / "Common/Functional/CalamityEquipment.cs").read_text(encoding="utf-8")
    for key in ("StackCalamityGloves", "RemoveCalamitySummonPenalty"):
        require(re.search(r'\[DefaultValue\(false\)\]\s*\[BackgroundColor\([^)]*\)\]\s*public bool ' + key + ';', server) and
                key in calamity and all((key + ": {") in file.read_text(encoding="utf-8") for file in
                (root / "Localization/Config").glob("*.hjson")), key + " is opt-in and localized")
    require('ModLoader.HasMod("CalamityMod")' in calamity and 'summonHook?.Dispose()' in calamity and
            "CalamityEquipment.Apply(this)" in set_player and
            (root / "docs/tests/CalamityEquipmentTests.csproj").is_file(), "Optional Calamity integration and hook cleanup")
    bridge = (root / "Common/Functional/ArmorSetFrameworkBridge.cs").read_text(encoding="utf-8")
    require(build.get("sortAfter") == "Antisocial, CalamityMod, armor, AccBag" and
            build.get("sortBefore") == "MultipleArmorSetsFramework, CatalystMod" and
            "PostUpdateBuffs()" in set_player and ".Sync(Player)" in set_player and
            'Enum.Parse(mode, "禁用"), Enum.Parse(mode, "启用")' in bridge and
            "api.Register.Invoke" in bridge and "api.Remove.Invoke" in bridge and
            "next == registered" in bridge and "套装文本映射缓存" in bridge and
            "SocialArmorSetCheat" in set_tooltip and "StaleExternalSet" in set_tooltip and
            all(x not in bridge for x in ("GrantArmorBenefits(", "GrantPrefixBenefits(", "UpdateArmorSets(")),
            "Optional framework registration grants sets only and keeps hover text separate")
    require("player.setBonus = string.Empty;" in set_runtime and
            set_runtime.index("player.setBonus = string.Empty;") < set_runtime.index("RunExtraSet(player);") <
            set_runtime.index("player.setBonus = originalSetBonus;") and
            "ArmorSetTooltipPolicy.MatchesSample" in set_runtime and
            "ArmorSetTooltipPolicy.CurrentPartAllowed" in set_runtime and
            "FunctionalArmorRuntime.Excluded(config, item)" in set_runtime and
            "ArmorSetTooltipPolicy.SameStamp" in set_runtime and
            "ArmorSetTooltipPolicy.ExactHover" in set_tooltip and
            "ReferenceEquals(hoveredInventory[hoveredSlot], hoveredOriginal)" in set_tooltip and
            'HudTooltipText.AppendNativeLines(mod, lines, "VanitySetDescription", description, full: true)' in bonus_text and
            'ArmorBonusText.Append(Mod, extra, text)' in set_tooltip and
            'ArmorBonusText.Append(Mod, tooltips,' in read("Common/Items/ArmorCase.cs") and
            all(s in bonus_text for s in ("[c/F29AAE:", "[c/AAAAAA:", "Statistics.None")) and
            "tooltips.AddRange(extra)" in set_tooltip and
            "UpdateArmorSets(" not in set_tooltip and "ItemLoader.UpdateArmorSet(" not in set_tooltip,
            "VII-F r4 Phase 3 isolated set text, exact hover and read-only presentation")
    armor_runtime = (root / "Common/Functional/FunctionalArmorRuntime.cs").read_text(encoding="utf-8")
    buff = (root / "Common/Status/EquipmentStatusBuff.cs").read_text(encoding="utf-8")
    require("pieceTooltip.Publish" in armor_runtime and "pieceTooltip.Clear()" in armor_runtime and
            "pieceTooltip.Completed" in armor_runtime and "ArmorSlotTooltipPolicy.Resolve" in armor_runtime and
            "ArmorPieceTooltipSnapshot" in tooltip_policy and "now - tick > 6" in tooltip_policy and
            'tooltips.Insert(0, new TooltipLine(Mod, "ArmorSlotState"' in set_tooltip and
            "ArmorTooltip." in set_tooltip and "FunctionalArmorRuntime.TooltipState" in set_tooltip and
            "SeriesTooltipContract = 1" in buff and "EquipmentDiagnostics.BuffSummary()" in buff and
            "internal static string BuffSummary()" in diagnostics and "StatusTooltip." in diagnostics,
            "VII-F r4 Phase 4-A armor status and native compact status summary")
    for lang in ("en-US", "zh-Hans"):
        data = (root / f"Localization/Config/{lang}_Mods.EquipmentVanitySwitch.hjson").read_text(encoding="utf-8")
        for section, keys in (("ArmorTooltip", ("Effective", "Disabled", "NotEffective", "Error", "ExternalOwner")),
                              ("StatusTooltip", ("Functional", "NativeAccessories", "ModAccessories", "ArmorPieces",
                                "NativeSetPasses", "ModSetPasses", "On", "Off", "Disabled", "Unavailable", "Suspended"))):
            body = data.split("\n" + section + ": {", 1)[1].split("\n}", 1)[0]
            require(all(key + ":" in body for key in keys), section + " independent localization " + lang)
        require(all(key in data for key in ("AccessoryTooltip:", "Effective:", "Disabled:",
            "NotEffective:", "Error:", "ExternalOwner:")), "VII-F bilingual accessory tooltip states " + lang)
        require(source_labels(data, lang), "Series source label and native owner " + lang)
        for section in ("AccessoryTooltip", "SetTooltip"):
            body = data.split("\n" + section + ": {", 1)[1].split("\n}", 1)[0]
            require(source_labels(body, lang),
                    section + " independent source localization " + lang)
        for section, labels in (
            ("AccessoryTooltip", ("EffectsAndPrefix", "EffectsOnly", "PrefixOnly", "NoPrefix",
                "ModEffectsOff", "PrefixModOff", "FunctionalOnly", "ModSlotsOff", "WingsOff", "ShoesOff",
                "WingPriority", "Unsupported", "NativeLimit", "FirstSlotsLimit", "ModLimit")),
            ("ArmorTooltip", ("PieceAndSet", "PieceOnly", "SetOnly", "PartOff", "NoSet"))):
            keys = labels + ("Excluded", "Locked", "Difficulty", "Unconfirmed")
            body = data.split("\n" + section + ": {", 1)[1].split("\n}", 1)[0]
            entries = {row.split(":", 1)[0].strip(): row.split(":", 1)[1].strip() for row in body.splitlines() if ":" in row}
            require(all(entries.get(key) and entries[key].count("{0}") == int(key.endswith("Limit"))
                        for key in keys), section + " details and slot counts " + lang)
        require("EnableArmorSetBonuses:" in data, "VII-D2 bilingual set setting " + lang)
        require(all(key in data for key in ("ShowSourceMod:", "SetTooltip:", "VanitySetBonus:",
            "ModCallbacksAllowed:", "ModCallbacksDisabled:", "ModCallbacksHint:", "SourceMod:", "VanillaSource:")),
            "VII-D2 bilingual set tooltip and source attribution " + lang)
    require(all((root / name).is_file() for name in
            ("Common/Diagnostics/EquipmentDiagnostics.cs", "Common/Diagnostics/EquipmentObservationPolicy.cs",
             "Common/Diagnostics/EquipmentStatisticsUISystem.cs", "Common/Status/EquipmentStatusBuff.cs",
             "Common/Status/EquipmentStatusSystem.cs", "docs/tests/EquipmentObservationTests.csproj",
             "docs/api_public_v1.md")), "VII-E statistics, independent HUD and status candidate")
    require((root / "docs/development_standard_addendum_2026_12_09.md").is_file(),
            "EVS historical Server Settings and HJSON DS addendum")
    dispatcher = (root / "Common/Functional/NativeAccessoryGrantDispatcher.cs").read_text(encoding="utf-8")
    execution = (root / "Common/Functional/AccessoryExecution.cs").read_text(encoding="utf-8")
    require("Dictionary<VanitySlotKey, bool>" in dispatch and "hide[candidate.Key]" in dispatch,
            "VII-C accessory hide state is keyed by logical slot identity")
    require("candidate.Item.Same" not in execution and "WingSlot > 0" not in execution and
            "Action<TPlayer, AccessoryCandidate<TItem>> functional" in execution and
            "AccessoryGrant.Functional" in execution,
            "VII-C repeated item references/types and multiple wings remain independently dispatchable")
    require("(!item.expertOnly || Main.expertMode)" in eligibility and "masterOnly" not in eligibility and
            "AccessoryGrant.Functional" in functional,
            "VII-C native item difficulty follows Antisocial 1.7")
    # E.2: verify actual config ordering, native warning semantics, and independent HUD.
    require(client.index('[Header("StatusDisplay")]') < client.index("public bool ShowStatusBuff") <
            client.index("public bool ShowSourceMod") < client.index('[Header("Diagnostics")]'),
            "Status source setting after Status Buff and before Diagnostics")
    require(re.search(r'\[Header\("ModCompatibility"\)\]\s*\[DefaultValue\(true\)\]\s*\[BackgroundColor\(116, 46, 53\)\]\s*public bool EnableModEquipmentEffects = true;', server) is not None,
            "Extra Mod equipment callback risk row")
    require('[c/E3C989:{L("Greeting")}]' in welcome and "GetAssignedKeys()" in welcome and
            "EquipmentStatisticsUISystem.ToggleKey" in welcome and "EquipmentStatisticsUISystem.PrintKey" in welcome and
            'L("StatisticsKeys")' not in welcome, "Gold greeting and actual keyboard bindings")
    for lang, warning in (("en-US", "［Use at your own risk］"), ("zh-Hans", "［后果自负］")):
        data = (root / f"Localization/Config/{lang}_Mods.EquipmentVanitySwitch.hjson").read_text(encoding="utf-8")
        local = data.split("EVSClientConfig: {", 1)[1].split("EVSServerConfig: {", 1)[0]
        require(local.index("ShowStatusBuff:") < local.index("ShowSourceMod:") < local.index("DebugMode:"),
                lang + ": status localization order")
        risk = data.split("EnableModEquipmentEffects: {", 1)[1].split("\n\t\t}", 1)[0]
        require("[c/FF9696:" in risk and risk.split("Tooltip:", 1)[1].strip().splitlines()[1].strip() == "[c/FF6E6E:" + warning + "]",
                lang + ": native risk label and warning")
    status_system = (root / "Common/Status/EquipmentStatusSystem.cs").read_text(encoding="utf-8")
    require('RegisterStatusBuffV1", Mod, buffType, true, 4, true' in status_system and
            "IsStatusBuffPanelOpenV1" in status_system and "PublishStatusBuffRowsV1" in status_system and
            "EquipmentDiagnostics.BuffSummary()" in buff and not re.search(r"\boverride\s+\w+\s+(?:PreDraw|PostDraw)\s*\(", buff),
            "SBM Panel Mode, native hover and inherited drawing")
    row = (root / "Common/UI/EquipmentStatisticsRow.cs").read_text(encoding="utf-8")
    section = (root / "Common/UI/ReadOnlySection.cs").read_text(encoding="utf-8")
    ui = (root / "Common/UI/EquipmentStatisticsUIState.cs").read_text(encoding="utf-8")
    policy = (root / "Common/UI/EquipmentStatisticsPolicy.cs").read_text(encoding="utf-8")
    require('new("", 1f)' in row and "Height.Set(64, 0)" in row and "ReadOnlyStatisticsLayout.Band(value, 27, 27)" in row and
            "new Color(242, 154, 174)" in row and "StatisticsRows.Hex" in row and "HudTooltipText.Show" in row and
            "Height.Set(34, 0)" in section and "band.Left.Set(8, 0)" in section and "ReadOnlyStatisticsLayout.Band(heading, 4, 26)" in section and
            "new ReadOnlySection(group)" in ui and "new UIScrollbar()" in ui and "RefreshTicks = 6" in policy and
            "Math.Min(480, width)" in policy and "Math.Min(520, height)" in policy,
            "Independent HUD follows series read-only presentation")
    # E.4: native lifecycle, optional selective gates, stable V1 IDs and risk presentation.
    full = (root / "Common/Functional/FullFunctionalityRuntime.cs").read_text(encoding="utf-8")
    evidence = (root / "Common/Diagnostics/EquipmentObservationPolicy.cs").read_text(encoding="utf-8")
    require(re.search(r'\[DefaultValue\(true\)\]\s*\[BackgroundColor\(116, 46, 53\)\]\s*public bool EnableFullFunctionalityMode = true;', server) is not None,
            "Full Functionality Mode starts on and keeps its risk color")
    require(server.index("public bool EnableModEquipmentEffects = true;") < server.index("public bool EnableFullFunctionalityMode = true;") < server.index('[Header("EffectiveSlots")]'),
            "Full Functionality Mode follows callback permission")
    require("public override void UpdateEquips()" in set_player and
            "FullFunctionalityRuntime.UpdateEquips(Player, config)" in set_player and
            set_player.index("FunctionalArmorRuntime.Commit(Player)") < set_player.index("FunctionalAccessoryRuntime.Commit(Player)") and
            "FunctionalAccessoryRuntime.Commit" not in grant_hooks and "FunctionalArmorRuntime.Commit" not in grant_hooks,
            "One public ModPlayer dispatch entry, no duplicate IL dispatch")
    require(all(t in full for t in ("p.GrantPrefixBenefits(item)", "p.GrantArmorBenefits(item)", "p.ApplyEquipFunctional(item,hide)",
            "ModdedIsItemSlotUnlockedAndUsable(i,p)", "slots.SlotCount", "p.hideVisibleAccessory[index-10]", "slot.HideVisuals",
            "options.UnlimitedNative ? 20 : 13 + options.NativeLimit", "FunctionalProviderCoverage.TryRead(out var coverage)",
            "InvokeSelective")) and
            all(t not in full for t in ("ModuleVersionId", "RequireUnmodifiedGrantTarget", "ModdedIsSpecificItemSlotUnlockedAndUsable", "VanityCosmeticSync.IsRemoteHidden", "baselineComplete")),
            "Full native path does not depend on reviewed IL identity or extra slot admission")
    require("options.FullFunctionality && options.ModCallbacks" in set_runtime and
            "if (!options.FullFunctionality) player.setBonus = string.Empty;" in set_runtime and
            "options.FullFunctionality && completed ? armor[0].headSlot" in set_runtime,
            "Native full set path and temporary state restoration")
    ids = re.findall(r'Add\("([^"]+)"', diagnostics)
    require(len(ids) == 47 and len(set(ids)) == 47 and ids[-1] == "State.ExecutionMode" and
            "Visibility.FunctionalArmor" in ids, "Existing statistics IDs plus functional armor control")
    require("new Evidence(v)" in diagnostics and "CountKey" in evidence and
            "BeginSets" in diagnostics and "!v.ArmorSuspended?v.SetObserved" not in diagnostics and
            "Fingerprint(Current(player))" in diagnostics and "lastChatSummary" not in diagnostics and
            "Print();" in diagnostics and "[EVS][DIAGNOSTICS][OBS]" in diagnostics,
            "Common status semantics, separate set evidence and log-only automatic diagnostics")
    for lang, warning, label in (("en-US","［Use at your own risk］","Enable full functionality mode"),("zh-Hans","［后果自负］","启用完整功能模式")):
        data = (root / f"Localization/Config/{lang}_Mods.EquipmentVanitySwitch.hjson").read_text(encoding="utf-8")
        risk = data.split("EnableFullFunctionalityMode: {",1)[1].split("\n\t\t}",1)[0]
        require("[c/FF9696:"+label+"]" in risk and risk.split("Tooltip:",1)[1].strip().splitlines()[1].strip() == "[c/FF6E6E:"+warning+"]",
                lang + ": Full Functionality risk label")
    require((root / "docs/tests/FullFunctionalityRuntimeTests.csproj").is_file() and
            (root / "docs/ats_parity_acceptance.md").is_file(), "Actual-source Full Functionality fixtures and target A/B gate")
    manifest = json.loads((root / "docs/e4_test_manifest.json").read_text(encoding="utf-8"))
    require(manifest["status"] == "AUTHORED_NOT_EXECUTED" and manifest["ds_blob"] == CORE_EVIDENCE_DS_PIN and
            manifest["actual_passed"] is None and manifest["expected_total"] ==
            sum(case["expected"] for group in ("csharp", "python", "native") for case in manifest[group]),
            "Current evidence budget without fabricated runtime pass")
    for case in manifest["csharp"]:
        project_path = root / case["project"]
        fixture = project_path.with_suffix(".cs")
        # Keep the historical E.4 evidence and check expanded fixtures separately.
        current_expected = {
            "VanitySlotPolicyTests": 86,
            "AccessoryExecutionTests": 31,
            "AccessoryTooltipPolicyTests": 58,
            "FunctionalAccessoryPolicyTests": 59,
            "ArmorSetPolicyTests": 97,
            "FullFunctionalityRuntimeTests": 22,
        }.get(project_path.stem, case["expected"])
        require(project_path.is_file() and fixture.is_file() and
                len(re.findall(r"\bCheck\s*\(", fixture.read_text(encoding="utf-8"))) - 1 == current_expected,
                "Current C# fixture count " + project_path.stem)
    require("ReadOnlyStatisticsLayout.GroupRows" in ui and "ReadOnlyStatisticsLayout.Section" in ui, "F.2 grouped full read-only layout")
    import hashlib
    layout_raw = (root / "Common/UI/ReadOnlyStatisticsLayout.cs").read_bytes()
    require(hashlib.sha1(b"blob " + str(len(layout_raw)).encode() + b"\0" + layout_raw).hexdigest() == "9586acd2173d971f04027d0778a1c613cfc50ef6", "Shared full statistics layout source")
    typed_raw = (root / "Common/UI/StatisticsRows.cs").read_bytes()
    require(hashlib.sha1(b"blob " + str(len(typed_raw)).encode() + b"\0" + typed_raw).hexdigest() == "ad5ac30f1b7da341b78a1c86550a9796f988ac37", "Shared V2 statistics source")
    require("GetStatisticsApiVersionV2" in cs and "GetStatisticsRowsV2" in cs, "Additive V2 statistics")
    require((root / "Common/Items/ArmorCase.png").read_bytes() ==
            (root / "docs/assets/equipment_vanity_switch/icon/small/body.png").read_bytes(),
            "Super Armor Pocket uses the unmodified 30px EVS dial")
    require(server.count("[CustomModConfigItem(typeof(IntegerPrecisionElement))]") == 5 and
            client.count("[CustomModConfigItem(typeof(IntegerPrecisionElement))]") == 3 and
            all("nameof(" + field + ")" in limit_editor for field in (
                "EVSServerConfig.ExtraArmorColumns", "EVSServerConfig.PocketDefense",
                "EVSServerConfig.PocketMobility", "EVSClientConfig.ArmorColumnOffsetX", "EVSClientConfig.ArmorColumnOffsetY")) and
            'lmc.Call("RegisterScalarEditor",Mod,typeof(global::EquipmentVanitySwitch.Common.UI.IntegerPrecisionElement),typeof(int))' in diagnostics,
            "Slot, defense and position precision settings and optional scalar compatibility")
    case_effects = read("Common/Functional/ArmorCaseEffects.cs")
    catalyst = read("Common/Functional/CatalystArmor.cs")
    require('ModLoader.HasMod("CatalystMod")' in catalyst and 'TryGetGlobalItem(instance' in catalyst and
            'drawHook?.Dispose()' in catalyst and 'p.GrantArmorBenefits(item)' in catalyst and
            'CatalystArmor.Defense(piece)' in case_effects and 'CatalystArmor.Complete(' in bridge and
            'Framework?.ApplyScoped(Player)' in set_player and 'registrations[i].ApplyScoped(Player)' in case_effects and
            (root / "docs/tests/CatalystProbe.cs.txt").is_file(),
            "Optional Catalyst piece state, scoped sets, visibility cleanup and regression probe")
    require("CatalystArmor.Describe(" in read("Common/Functional/FunctionalArmorSetTooltipGlobalItem.cs") and
            "CatalystArmor.Describe(" in read("Common/Items/ArmorCase.cs") and
            "CatalystArmor.EnsureSet(player)" in read("Common/Functional/FunctionalArmorSetRuntime.cs") and
            "(RingHook)DrawRing" in catalyst and "(OrbitHook)DrawOrbit" in catalyst and
            "RenderIntergelacticRocks" in read("docs/tests/CatalystProbe.cs.txt"),
            "Auric Tesla+ Shift details and owner-side ring checks")
    armor_rolls = read("Common/ArmorReforging.cs")
    misc_rolls = read("Common/MiscReforging.cs")
    require('!ModLoader.HasMod("ArmorReforge")' in armor_rolls and
            '!ModLoader.HasMod("EquipmentReforge")' in misc_rolls and
            "IsLoadingEnabled(Mod mod) => ArmorSlots.Provider" in armor_rolls and
            "IsLoadingEnabled(Mod mod) => MiscSlots.Provider" in misc_rolls and
            "player.GrantPrefixBenefits(item)" in armor_rolls and
            "ArmorSlots.Grant(p, item)" in full and "ArmorSlots.Grant(wearer, item)" in armor_runtime and
            "ArmorSlots.Grant(Player, piece)" in case_effects and
            all((root / f"docs/tests/{name}Probe.cs.txt").is_file() for name in ("Armor", "Misc")),
            "Armor and miscellaneous equipment elect separate providers and cover all armor grant paths")
    require(all(key in server for key in ("PocketStats", "PocketBaseDefense", "PocketSets", "PocketMobility = 100")) and
            case_effects.index("ArmorSlots.Grant(Player, piece)") < case_effects.index("new PocketMobility(Player)") <
            case_effects.index("CatalystArmor.GrantExtra(Player, piece)") < case_effects.index("before.Retain(Player, mobility)") <
            case_effects.index("private void ApplyCaseSets()") and
            "pocket == null ? 100" in case_effects and "pending.PocketMobility % 10" in server,
            "Pocket movement scales direct piece grants only")
    require(all(f"public int ArmorColumnOffset{axis} {{ get; set; }}" in client for axis in "XY") and
            all('public bool ' + flag + ' { get; set; }' in client for flag in ("CompactPockets", "HidePocketIcons")),
            "Client armor settings follow Appearance in the tML fields-first member list")
    for name, size in (("icon.png", 80), ("icon_small.png", 30), ("icon_workshop.png", 512), ("Common/Status/EquipmentStatusBuff.png", 30)):
        data = (root / name).read_bytes() if (root / name).is_file() else b""
        require(data[:8] == b"\x89PNG\r\n\x1a\n" and len(data) >= 24 and
                int.from_bytes(data[16:20], "big") == size and int.from_bytes(data[20:24], "big") == size,
                "Native placeholder or final asset dimensions " + name)
    require("override string Texture" not in buff and (root / "Common/Status/EquipmentStatusBuff.png").is_file() and
            (root / "icon_small.png").is_file() and
            (root / "Common/Status/EquipmentStatusBuff.png").read_bytes() == (root / "icon_small.png").read_bytes(),
            "Native status texture exact small icon copy")
    from native_section_contract import audit_native_sections
    for error in audit_native_sections(root, "EquipmentVanitySwitch"):
        require(False, error)
    require("r.Take(4).All(x=>x.All(c=>!char.IsControl(c)))" in evidence and
            r"r[4].All(c=>!char.IsControl(c) || c is '\r' or '\n' or '\t')" in evidence and
            "EquipmentObservationPolicy.ValidRows(StatisticsRows.V1(rows))" in diagnostics,
            "EVS provider validation accepts only legal multiline tooltip controls")
    # IV.2 first-public-release documentation; no package/publication claim.
    readme = read("README.md")
    require("version-v" + build.get("version", "") + "-" in readme and "id=3854015368" in readme,
            "README tracked version badge and real Workshop identity")
    require("docs/*" in build.get("buildIgnore", "").split(", ") and
            "description_workshop.txt" in build.get("buildIgnore", "").split(", "),
            "Documentation excluded from package")
    for rel in ("description.txt", "description_workshop.txt", "CHANGELOG.md", "changelog.txt",
                "RELEASE_NOTES.md", "docs/releases/README.md", "docs/screenshots/README.md",
                "THIRD_PARTY_NOTICES.md"):
        require(bool(read(rel).strip()), "Nonempty publication document " + rel)
    require("THIRD_PARTY_NOTICES.md" in readme and "Antisocial" in read("THIRD_PARTY_NOTICES.md"),
            "Independent implementation and third-party provenance linked")
    require("Phase VII-A scaffold" in read("CHANGELOG.md") and
            blob_sha((root / "docs/releases/v0.1.0.md").read_bytes()) == "ccd8ecc58e7baccaf6d512220d48aaa6c8183341",
            "Historical scaffold notes retained exactly")
    workshop = read("description_workshop.txt")
    workshop_file = root / "description_workshop.txt"
    release_title = read("RELEASE_NOTES.md").partition("\n")[0].removeprefix("# ").strip()
    require(f'| v{build["version"]} | {release_title} | [Current notes](../../RELEASE_NOTES.md) |'
            in read("docs/releases/README.md").splitlines(), "Release index matches the current title and version")
    require(all(term in text for text in (readme, workshop, read("docs/compatibility.md"))
                for term in ("Multiple Armor Sets Framework", "Exodus Wings", "逸界之翼", "手套", "跨职业")),
            "Framework and Calamity options are covered on player-facing pages")
    workshop_bytes = max(workshop_file.stat().st_size if workshop_file.is_file() else 0,
                         len(workshop.replace("\n", "\r\n").encode("utf-8")) + 3)
    require(workshop_bytes < 8000, f"Workshop UTF-8 budget: {workshop_bytes}/8000")
    tags = []
    balanced = True
    for match in re.finditer(r"\[(/?)(h1|h2|b|i|list|hr|url)(?:=[^\]]+)?\]", workshop):
        closing, tag = match.groups()
        if closing:
            if not tags or tags.pop() != tag:
                balanced = False
                break
        else:
            tags.append(tag)
    require(balanced and not tags, "Workshop BBCode tag balance")
    for rel in ("icon.png", "icon_workshop.png"):
        require(rel in readme, "README artwork reference " + rel)
    icon_blobs = {
        "icon.png": "1652bc577facbf2a39017af6490bd6a8979ad66d",
        "icon_small.png": "a95762f29f3867a9940b36cbc308f3c64084a101",
        "icon_workshop.png": "36a63fc9c56679ce92b8fcbabefb7c4e1722f8e9",
    }
    for rel, expected_blob in icon_blobs.items():
        p = root / rel
        require(p.is_file() and blob_sha(p.read_bytes()) == expected_blob,
                "Official Icon v3 bytes " + rel)
    # Collection artwork. Pin the approved static fallbacks alongside the shared inventory.
    for collection_rel, collection_blob in {
        "docs/assets/collection/background.png": "de2474f5700e0f4a94ac1f25da7964d45db5b3a5",
        "docs/assets/collection/cover.png": "a16c216330697d328bf1c081a5a24a041f7a76ee",
        "docs/assets/divider/cover.png": "5a9086e2d60300bbc9cb186fa17b07a5436d8923",
        "docs/assets/collection/cover/title/en.png": "41f00cca5420d779b608b8431eff90d81516c609",
        "docs/assets/collection/cover/title/slogan.png": "c009f0f86f3ee97368f966db5d2a40e24b5bd2ef",
        "docs/assets/collection/cover/title/zh.png": "4977fae05319efd760ef102646e67795782a31fb",
    }.items():
        collection_path = root / collection_rel
        collection_raw = collection_path.read_bytes() if collection_path.is_file() else b""
        require(hashlib.sha1(b"blob " + str(len(collection_raw)).encode() + b"\0" + collection_raw).hexdigest() == collection_blob, "Collection artwork bytes: " + collection_rel)
    require(not (root / "assets/collection").exists() and not (root / "screenshots").exists(), "Collection/screenshot paths under docs")
    # Pin the gallery index, archive and both languages to the reviewed crops.
    require(hashlib.sha256((root / "docs/screenshots/manifest.json").read_bytes()).hexdigest() ==
            "b46208e63ceb9479f50d04e004d043d390e68ff11b7880c56dee938473adbd5e", "Reviewed screenshot manifest")
    # Icon v3 publication assets: exact original bytes, including sibling documentation copies.
    for rel, expected_blob in {
        "docs/assets/movement_speed_limiter/icon.png": "fc3133c99785fbc09cc1e164ff7826844c9aff05",
        "docs/assets/movement_speed_limiter/icon/small.png": "87a215f8d0781dd99eef5dbc27250c72716d397b",
        "docs/assets/movement_speed_limiter/icon/workshop.png": "74176d7a3d01ede25ad8dfd7ad5a13b4d3868dbc",
        "docs/assets/live_mod_config/icon.png": "371a340efd5995f6f1715fc8d349f78df4699382",
        "docs/assets/live_mod_config/icon/small.png": "cb0f0dc2215988b149c98e4f996fcb32f44d4fc0",
        "docs/assets/live_mod_config/icon/workshop.png": "8573f86510be9bd3ca427550fc6fb708b7c23d8b",
        "docs/assets/opacity_transparency_controller/icon.png": "3613e2ae7b4fe15b61da60f0538aa2076c7bab26",
        "docs/assets/opacity_transparency_controller/icon/small.png": "da56d539b27cfe9b07a02875729d9b69dbe62650",
        "docs/assets/opacity_transparency_controller/icon/workshop.png": "819311cb3375849589a8f591b3c2461fc76f880c",
        "icon.png": "1652bc577facbf2a39017af6490bd6a8979ad66d",
        "icon_small.png": "a95762f29f3867a9940b36cbc308f3c64084a101",
        "icon_workshop.png": "36a63fc9c56679ce92b8fcbabefb7c4e1722f8e9",
        "docs/assets/summon_buff_manager/icon.png": "cf14505d16ddf9ed66485766dbd17ef5ea04219b",
        "docs/assets/summon_buff_manager/icon/small.png": "821d0e38ab76febcc034245a780608a2c163059f",
        "docs/assets/summon_buff_manager/icon/workshop.png": "39a2592c209df7d5f9bdde1b9cbdc59c4c1e6169",
        "Common/Status/EquipmentStatusBuff.png": "a95762f29f3867a9940b36cbc308f3c64084a101",
    }.items():
        asset = root / rel
        raw = asset.read_bytes() if asset.is_file() else b""
        size = 512 if rel.endswith(("icon_workshop.png", "/icon/workshop.png")) else 80 if rel.endswith("/icon.png") or rel == "icon.png" else 30
        require(raw[:8] == b"\x89PNG\r\n\x1a\n" and len(raw) >= 24 and
                int.from_bytes(raw[16:20], "big") == size and int.from_bytes(raw[20:24], "big") == size and
                hashlib.sha1(b"blob " + str(len(raw)).encode() + b"\0" + raw).hexdigest() == expected_blob,
                "Icon v3 exact asset " + rel)
        if rel.startswith("docs/assets/") and rel.endswith("/icon/small.png"):
            require(readme.count(rel) == 1, "Sibling icon reference " + rel)
    require(not any((root / "docs").glob("assets_*")) and not (root / "docs/assests").exists(), "Canonical docs/assets paths")
    from publication_contract import audit_publication
    publication_raw = (root / "docs/publication_contract.py").read_bytes()
    require(hashlib.sha1(b"blob " + str(len(publication_raw)).encode() + b"\0" + publication_raw).hexdigest() == "3d832771d968ba149e72ec350a39e18c844c9807", "Canonical publication contract")
    for error in audit_publication(root, "EquipmentVanitySwitch"):
        require(False, error)
    acceptance = root / "docs/first_publication_acceptance.md"
    require(acceptance.is_file() and blob_sha(acceptance.read_bytes()) == "497a5450f5dc25dcf1127f24cbf1c4dd93047469",
            "Pinned first-publication acceptance receipt")
    if prepublication_package is not None:
        pkg = Path(prepublication_package)
        require(pkg.is_file() and hashlib.sha256(pkg.read_bytes()).hexdigest() ==
                "2925df84499bb1ee3baa1c51cbbead4d86db5904c77e5282754b15e252fa9fa1",
                "Historical accepted EVS v4.1.1 Round 2 package (not a v4.1.3 package check)")
    if final:
        print("NOTE: Workshop identity and actual installation are verified separately after upload.")
    print("Scoped structural checks:", "FAIL" if errors else "PASS (not build/runtime evidence)")
    return not errors


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--allow-unbootstrapped", action="store_true", help="Inspect ZIP skeleton only; does not pass shared baseline import")
    p.add_argument("--final", action="store_true")
    p.add_argument("--prepublication-package", type=Path, help="Historical v4.1.1 only: verify the exact accepted first-upload package")
    a = p.parse_args()
    sys.exit(0 if check(ROOT, a.allow_unbootstrapped, a.final, a.prepublication_package) else 1)

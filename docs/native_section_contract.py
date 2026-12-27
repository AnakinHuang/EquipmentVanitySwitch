"""Joint III-F native configuration header and precision source audit.
Lexical checks of the series-owned native HJSON shape, not a general parser.
Actual rendered order and keyboard behavior still require target acceptance.
"""
import re

PAGES = {
  "MovementSpeedLimiter": [
    [
      "Common/MovementSpeedClientConfig.cs",
      [
        [
          "General",
          509
        ],
        [
          "GroundMovement",
          54
        ],
        [
          "Jumping",
          53
        ],
        [
          "Flight",
          493
        ],
        [
          "StatusDisplay",
          395
        ],
        [
          "Diagnostics",
          3123
        ]
      ]
    ],
    [
      "Common/MovementSpeedServerConfig.cs",
      [
        [
          "ServerSettings",
          327
        ],
        [
          "General",
          509
        ],
        [
          "GroundMovement",
          54
        ],
        [
          "Jumping",
          53
        ],
        [
          "Flight",
          493
        ]
      ]
    ]
  ],
  "LiveModConfig": [
    [
      "Common/LiveModConfigClientConfig.cs",
      [
        [
          "General",
          509
        ],
        [
          "Launcher",
          198
        ],
        [
          "Input",
          530
        ],
        [
          "StatusDisplay",
          395
        ],
        [
          "Diagnostics",
          3123
        ]
      ]
    ]
  ],
  "ProjectileEffectOpacity": [
    [
      "OpacityConfig.cs",
      [
        [
          "General",
          509
        ],
        [
          "MapVisibility",
          297
        ],
        [
          "VisibleMapAppearance",
          893
        ],
        [
          "Projectiles",
          184
        ],
        [
          "Armor",
          90
        ],
        [
          "Accessories",
          493
        ],
        [
          "WeaponsAndTravel",
          24
        ],
        [
          "ManualClassification",
          149
        ],
        [
          "Exclusions",
          156
        ],
        [
          "StatusDisplay",
          395
        ],
        [
          "Diagnostics",
          3123
        ]
      ]
    ]
  ],
  "SummonBuffManager": [
    [
      "Common/BuffCapacityConfig.cs",
      [
        [
          "Capacity",
          289
        ]
      ]
    ],
    [
      "Common/Minions/MinionAuthorityConfig.cs",
      [
        [
          "ServerSettings",
          327
        ],
        [
          "Policy",
          1309
        ]
      ]
    ],
    [
      "Common/Minions/MinionPriorityConfig.cs",
      [
        [
          "Policy",
          1309
        ],
        [
          "Priority",
          753
        ],
        [
          "Compatibility",
          398
        ],
        [
          "Diagnostics",
          3123
        ]
      ]
    ],
    [
      "Common/Hud/BuffHudConfig.cs",
      [
        [
          "General",
          509
        ],
        [
          "Grouping",
          48
        ],
        [
          "Appearance",
          289
        ],
        [
          "Rules",
          753
        ],
        [
          "Custom",
          1923
        ],
        [
          "StatusDisplay",
          395
        ],
        [
          "Diagnostics",
          3123
        ]
      ]
    ]
  ],
  "EquipmentVanitySwitch": [
    [
      "Common/EVSClientConfig.cs",
      [
        [
          "General",
          509
        ],
        [
          "Appearance",
          289
        ],
        [
          "ArmorColumns",
          81
        ],
        [
          "ArmorPockets",
          3093
        ],
        [
          "StatusDisplay",
          395
        ],
        [
          "Diagnostics",
          3123
        ]
      ]
    ],
    [
      "Common/EVSServerConfig.cs",
      [
        [
          "ServerSettings",
          327
        ],
        [
          "General",
          509
        ],
        [
          "ArmorReforge",
          35
        ],
        [
          "MiscReforge",
          84
        ],
        [
          "ArmorEffects",
          90
        ],
        [
          "ArmorColumns",
          81
        ],
        [
          "ArmorPockets",
          3093
        ],
        [
          "AccessoryEffects",
          536
        ],
        [
          "ModCompatibility",
          1344
        ],
        [
          "EffectiveSlots",
          3335
        ],
        [
          "ModEffectiveSlots",
          407
        ],
        [
          "AccessoryCategories",
          493
        ],
        [
          "Calamity",
          1343
        ],
        [
          "Exclusions",
          156
        ]
      ]
    ]
  ]
}
COMMON_TITLES = {
  "ServerSettings": [
    "Server settings",
    "服务端设置"
  ],
  "General": [
    "General",
    "常规设置"
  ],
  "Appearance": [
    "Appearance",
    "外观"
  ],
  "StatusDisplay": [
    "Status display",
    "状态显示"
  ],
  "Diagnostics": [
    "Debug Mode",
    "调试模式"
  ]
}

def parse_headers(data, config):
    block = re.search(r"(?ms)^\t" + re.escape(config) + r": \{\n(.*?)^\t\}", data)
    if not block:
        raise ValueError("Missing config " + config)
    body = block.group(1)
    nested = re.findall(r"(?ms)^\t\tHeaders: \{\n(.*?)^\t\t\}", body)
    dotted = re.findall(r"(?m)^\t\tHeaders\.(\w+): (.+)$", body)
    if len(nested) > 1 or (nested and dotted):
        raise ValueError("Mixed or duplicate Header structures: " + config)
    if nested:
        pairs = []
        for line in nested[0].splitlines():
            match = re.fullmatch(r"\t\t\t(\w+): (.+)", line)
            if not match:
                raise ValueError("Invalid Header line: " + config)
            pairs.append(match.groups())
    else:
        pairs = dotted
    rows = []
    for key, value in pairs:
        match = re.fullmatch(r'"\[i:(\d+)\] ([^"\r\n]+)"', value)
        if not match:
            raise ValueError("Missing or malformed native item tag: " + config + "." + key)
        rows.append((key, int(match[1]), match[2]))
    return rows

def header_errors(rows, expected, lang):
    errors = []
    if [[key, item] for key, item, _ in rows] != expected:
        errors.append("Header order/key/icon contract differs")
    if len({item for _, item, _ in rows}) != len(rows):
        errors.append("Duplicate icon on one native config page")
    for key, _, title in rows:
        if key in COMMON_TITLES and title != COMMON_TITLES[key][0 if lang == "en-US" else 1]:
            errors.append("Shared title differs: " + key)
    return errors

def precision_errors(source, owner):
    # Scope the prohibition to our native config editor; LMC's independent
    # overlay and other legitimately owned input contexts are not changed.
    required = ("Main.clrInput()", "PlayerInput.WritingText = true",
                "Main.instance.HandleIME()", "Main.GetInputText(text)",
                "Main.inputTextEnter", "Main.inputTextEscape",
                "Main.hasFocus", "OnDeactivate()", "Cancel()", "Commit()",
                "input.Left.Set(0f, 0f)", "input.Top.Set(0f, 0f)",
                "input.Width.Set(0f, 1f)", "input.Height.Set(0f, 1f)",
                "input.IgnoresMouseInteraction = !", "if (IgnoresMouseInteraction || focused")
    missing = [token for token in required if token not in source]
    errors = [owner + ": missing native precision guard " + token for token in missing]
    if "CurrentInputTextTakerOverride" in source:
        errors.append(owner + ": native precision must not claim global text override")
    return errors

def audit_native_sections(root, owner):
    errors = []
    for path, expected in PAGES[owner]:
        config = path.rsplit("/", 1)[-1].removesuffix(".cs")
        source = (root / path).read_text(encoding="utf-8")
        actual = re.findall(r'\[Header\("(\w+)"\)\]', source)
        if actual != [key for key, _ in expected]:
            errors.append(config + ": native Header declaration order differs")
        for lang in ("en-US", "zh-Hans"):
            data = (root / f"Localization/Config/{lang}_Mods.{owner}.hjson").read_text(encoding="utf-8")
            try:
                rows = parse_headers(data, config)
                errors.extend(f"{lang}/{config}: {error}" for error in header_errors(rows, expected, lang))
            except ValueError as exc:
                errors.append(f"{lang}/{config}: {exc}")
    path = "Common/UI/MovementSpeedAdjustmentElement.cs" if owner == "MovementSpeedLimiter" else "Common/UI/NativeIntegerPrecision.cs"
    errors.extend(precision_errors((root / path).read_text(encoding="utf-8"), owner))
    return errors

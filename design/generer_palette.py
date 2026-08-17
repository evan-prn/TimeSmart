"""Genere les palettes claire et sombre de l'application, plus les jeux d'accent.

Le tableau ci-dessous est le seul endroit ou une couleur de la maquette est nommee.
Les valeurs hexadecimales ne sont jamais recopiees a la main : elles sont calculees
par oklch_to_srgb.py, ce qui supprime le risque d'erreur de transcription.

La maquette n'existe qu'en clair. La palette sombre est donc *derivee*, et non
dessinee : chaque couleur garde sa teinte et sa chroma, seule sa clarte est
retransposee dans une plage adaptee a un fond sombre. La regle depend de ce que la
couleur designe, d'ou la categorie portee par chaque section :

  surface  les fonds, du plus recule au plus proche. L'ordre est preserve : une carte
           reste plus claire que la page derriere elle, en clair comme en sombre.
  border   les traits de separation, remontes juste assez pour rester visibles.
  text     les textes, dont la clarte s'inverse : le plus fonce devient le plus clair.
  accent   la couleur de marque, eclaircie pour tenir sur fond sombre.
  tint     les fonds teintes de statut, qui deviennent des teintes sombres saturees.
  ink      les textes de statut, eclaircis pour rester lisibles sur ces teintes.
  fixed    ce qui ne bouge pas : blanc pur, carte deja sombre, ombres.

Usage : python design/generer_palette.py
"""

from pathlib import Path

from oklch_to_srgb import vers_hex

BLANC = "#FFFFFF"

# ---------------------------------------------------------------------------
# Couleurs de la maquette, groupees par role. (L, C, H) ou (L, C, H, alpha).
# ---------------------------------------------------------------------------

SECTIONS = [
    ("Coque et surfaces", "surface", {
        # Fond des cartes : blanc en clair, mais il doit s'assombrir comme les autres
        # surfaces, d'ou une valeur OKLCH plutot qu'un blanc litteral.
        "Surface":              (1.0,   0.0,   255),
        "AppBackground":        (0.945, 0.006, 255),
        "SidebarBackground":    (0.978, 0.003, 255),
        "EntryPanelBackground": (0.988, 0.002, 255),
        "HoverSurface":         (0.965, 0.004, 255),
        "HoverSurfaceSoft":     (0.985, 0.002, 255),
        "IconNeutralBackground": (0.955, 0.004, 255),
        "KeycapBackground":     (0.96,  0.004, 255),
        "GaugeTrack":           (0.955, 0.004, 255),
        "MenuHoverBackground":  (0.93,  0.005, 255),
        "DayOutOfMonthBackground": (0.985, 0.002, 255),
        "DayWeekendBackground": (0.975, 0.003, 255),
        "ModalSidebarBackground": (0.977, 0.003, 255),
        "ModalFooterBackground": (0.99,  0.002, 255),
        "SegmentTrackBackground": (0.963, 0.004, 255),
    }),

    ("Bordures", "border", {
        "WindowBorder":     (0.885, 0.006, 255),
        "PanelBorder":      (0.925, 0.005, 255),
        "CardBorder":       (0.915, 0.005, 255),
        "BorderStrong":     (0.84,  0.006, 255),
        "BorderSubtle":     (0.955, 0.003, 255),
        "Divider":          (0.945, 0.004, 255),
        "DividerSoft":      (0.955, 0.004, 255),
        "InputBorder":      (0.90,  0.005, 255),
        "ButtonBorder":     (0.91,  0.005, 255),
        "IconButtonBorder": (0.92,  0.005, 255),
        "LegendEmptyBorder": (0.89,  0.005, 255),
        "ModalBorder":      (0.895, 0.005, 255),
        "ChartBaseline":    (0.9,   0.005, 255),
        "TrafficDot":       (0.87,  0.005, 255),
        "DayOkBorder":      (0.905, 0.045, 155),
        "DaySupBorder":     (0.915, 0.055, 80),
        "DayDueBorder":     (0.905, 0.004, 255),
    }),

    ("Textes", "text", {
        "TextPrimary":       (0.24,  0.015, 255),
        "TextPrimaryStrong": (0.22,  0.015, 255),
        "TextHeading":       (0.3,   0.012, 255),
        "TextChartLabel":    (0.35,  0.012, 255),
        "TextEmphasis":      (0.4,   0.012, 255),
        "TextStrong":        (0.45,  0.012, 255),
        "TextNav":           (0.48,  0.012, 255),
        "TextBody":          (0.5,   0.012, 255),
        "TextSecondary":     (0.55,  0.012, 255),
        "TextLegend":        (0.58,  0.012, 255),
        "TextMuted":         (0.6,   0.01,  255),
        "TextDayNumber":     (0.62,  0.01,  255),
        "TextCaption":       (0.65,  0.01,  255),
        "TextFaint":         (0.68,  0.01,  255),
        "TextHint":          (0.7,   0.01,  255),
        "TextAxis":          (0.72,  0.01,  255),
        "TextVersion":       (0.74,  0.01,  255),
        "KeycapForeground":  (0.62,  0.01,  255),
        "IconNeutralStroke": (0.48,  0.012, 255),
        "IconDownStroke":    (0.62,  0.01,  255),
        "DayNoneForeground": (0.70,  0.01,  255),
        "OwedValue":         (0.52,  0.008, 255),
        "OwedDelta":         (0.50,  0.008, 255),
        "DayDueForeground":  (0.53,  0.008, 255),
        "SearchHoverForeground": (0.35, 0.012, 255),
    }),

    ("Statuts : fonds teintes", "tint", {
        "DayOkBackground":         (0.958, 0.032, 155),
        "DaySupBackground":        (0.968, 0.042, 80),
        "DayDueBackground":        (0.962, 0.003, 255),
        "PositiveIconBackground":  (0.955, 0.035, 155),
        "PositiveBadgeBackground": (0.955, 0.032, 155),
        "NegativeBadgeBackground": (0.955, 0.03,  25),
        "DangerHoverBackground":   (0.985, 0.01,  25),
        "DangerZoneBackground":    (0.988, 0.008, 25),
    }),

    ("Statuts : textes et traits", "ink", {
        "DayOkForeground":   (0.44, 0.09, 155),
        "DaySupForeground":  (0.50, 0.10, 62),
        "PositiveStrong":    (0.47, 0.11, 155),
        "PositiveValue":     (0.50, 0.11, 155),
        "PositiveIcon":      (0.52, 0.11, 155),
        "PositiveDelta":     (0.48, 0.11, 155),
        "PositiveChip":      (0.42, 0.09, 155),
        "NegativeStrong":    (0.52, 0.14, 25),
        "NegativeValue":     (0.50, 0.14, 25),
        "NegativeChip":      (0.42, 0.10, 25),
        "DangerForeground":  (0.55, 0.10, 25),
        "DangerTitle":       (0.45, 0.13, 25),
        "DangerCaption":     (0.55, 0.05, 25),
        "DangerHoverBorder": (0.84, 0.07, 25),
        "DangerBorder":      (0.86, 0.06, 25),
        "DangerZoneBorder":  (0.925, 0.02, 25),
        "DangerSolid":       (0.52, 0.16, 25),
        "LegendComplete":    (0.72, 0.13,  155),
        "LegendOvertime":    (0.78, 0.14,  72),
        "LegendOwed":        (0.82, 0.006, 255),
        "BarNormal":         (0.72, 0.02,  258),
        "BarOvertime":       (0.66, 0.12,  155),
        "BarOwed":           (0.84, 0.006, 255),
        "ChartBarPositive":      (0.62,  0.115, 155),
        "ChartBarPositiveMuted": (0.87,  0.055, 155),
        "ChartBarNegative":      (0.64,  0.012, 255),
        "ChartBarNegativeMuted": (0.885, 0.006, 255),
        "ChartChipPositive":     (0.45,  0.10,  155),
        "ChartChipNegative":     (0.42,  0.015, 255),
        "ToastIconBackground":   (0.62,  0.13,  155),
    }),

    ("Invariants", "fixed", {
        # La carte de solde est deja sombre dans la maquette : elle ne s'inverse pas.
        "DarkCardBackground":     (0.255, 0.022, 258),
        "DarkCardBorder":         (0.32,  0.03,  258),
        "DarkCardIconBackground": (0.36,  0.05,  258),
        "DarkCardLabel":          (0.80,  0.015, 258),
        "DarkCardCaption":        (0.72,  0.02,  258),
        "ToastBackground":        (0.235, 0.02,  258),
        "ModalScrim":             (0.24,  0.02,  258, 0.30),
        "ShadowCard":             (0.2,   0.02,  255, 0.04),
        "ShadowRaised":           (0.2,   0.02,  255, 0.05),
        "ShadowSegment":          (0.2,   0.02,  255, 0.08),
        "ShadowDarkCard":         (0.30,  0.06,  258, 0.85),
        "ShadowToast":            (0.2,   0.03,  258, 0.7),
        "ShadowModal":            (0.2,   0.03,  258, 0.55),
    }),
]

# Seule couleur reellement invariante : le texte pose sur un aplat d'accent reste
# blanc dans les deux themes.
LITTERALES = {
    "OnAccent": (BLANC, "fixed"),
}

# ---------------------------------------------------------------------------
# Jeux d'accent. Cle = valeur de l'enumeration AccentColor du domaine.
# ---------------------------------------------------------------------------

ACCENTS = {
    "Blue":    (0.45, 0.13, 250),
    "Violet":  (0.53, 0.19, 288),
    "Teal":    (0.52, 0.11, 195),
    "Magenta": (0.48, 0.16, 330),
    "Green":   (0.46, 0.10, 155),
}


def jetons_accent(L, C, H, sombre=False):
    """Derive du choix d'accent tous les jetons qui en dependent.

    La maquette ne definit ces variantes que pour le bleu ; on en extrait la regle
    (survol a -0,07 de clarte, appui a -0,09, teintes tres claires a la meme teinte)
    et on l'applique aux cinq couleurs proposees.
    """
    if sombre:
        # Sur fond sombre, un accent a 0,45 de clarte manque de contraste : on le
        # remonte, et le survol s'eclaircit au lieu de s'assombrir.
        L = min(0.72, L + 0.16)
        return {
            "Accent":               (L, C, H),
            "AccentHover":          (min(0.80, L + 0.06), C, H),
            "AccentPressed":        (min(0.86, L + 0.10), C, H),
            "AccentSoft":           (0.30, 0.045, H),
            "AccentChipBackground": (0.28, 0.05, H),
            "AvatarBackground":     (0.30, 0.045, H),
            "AccentGlow":           (L, C, H, 0.55),
            "AccentGlowStrong":     (L, C, H, 0.60),
            "AccentGlowSoft":       (L, C, H, 0.40),
            "AccentFocusRing":      (L, C, H, 0.22),
        }

    return {
        "Accent":               (L, C, H),
        "AccentHover":          (max(0.0, L - 0.07), C, H),
        "AccentPressed":        (max(0.0, L - 0.09), C, H),
        "AccentSoft":           (0.93, 0.025, H),
        "AccentChipBackground": (0.955, 0.03, H),
        "AvatarBackground":     (0.93, 0.025, H),
        "AccentGlow":           (L, C, H, 0.9),
        "AccentGlowStrong":     (L, C, H, 0.95),
        "AccentGlowSoft":       (L, C, H, 0.6),
        "AccentFocusRing":      (L, C, H, 0.12),
    }


# ---------------------------------------------------------------------------
# Derivation de la clarte pour le theme sombre.
# ---------------------------------------------------------------------------

def _remap(valeur, depuis, vers):
    """Transpose lineairement une valeur d'une plage vers une autre."""
    d0, d1 = depuis
    v0, v1 = vers
    if d1 == d0:
        return v0
    position = (valeur - d0) / (d1 - d0)
    return v0 + max(0.0, min(1.0, position)) * (v1 - v0)


def clarte_sombre(L, categorie):
    if categorie == "surface":
        # 0,93 (le plus recule) -> 0,155 ; 1,0 (blanc) -> 0,225. L'ordre est conserve :
        # une carte reste posee au-dessus de son fond.
        return _remap(L, (0.93, 1.0), (0.155, 0.225))
    if categorie == "border":
        return _remap(L, (0.84, 0.96), (0.36, 0.27))
    if categorie == "text":
        # Inversion : le texte le plus fonce devient le plus clair. La borne basse
        # s'arrete a 0,52 pour qu'un texte attenue reste lisible sur fond sombre.
        return _remap(L, (0.22, 0.74), (0.96, 0.52))
    if categorie == "tint":
        # Un fond teinte tres clair devient une teinte sombre, a peine detachee du fond.
        return _remap(L, (0.955, 0.99), (0.245, 0.215))
    if categorie == "ink":
        # Les couleurs de statut sont deja moyennes : on les eclaircit sans les delaver.
        return min(0.86, L + 0.22)
    return L


def chroma_sombre(C, categorie):
    if categorie == "tint":
        # Une teinte sombre supporte plus de chroma qu'un lavis clair, sinon elle
        # devient un gris indistinct.
        return min(0.09, C * 2.6)
    if categorie == "ink":
        return C * 0.92
    return C


# Quelques couleurs ne se derivent pas : elles jouent sur le contraste avec leur
# entourage, et la regle generale inverserait leur intention.
#
# La carte de solde et le toast sont sombres au milieu de surfaces claires. En theme
# sombre, les laisser tels quels les ferait disparaitre dans le fond : on les remonte
# au-dessus des autres surfaces pour qu'ils gardent leur role de premier plan.
SOMBRE_EXPLICITE = {
    "DarkCardBackground":     (0.300, 0.026, 258),
    "DarkCardBorder":         (0.390, 0.032, 258),
    "DarkCardIconBackground": (0.440, 0.055, 258),
    "ToastBackground":        (0.320, 0.024, 258),
    "ModalSidebarBackground": (0.190, 0.004, 255),
    "ModalFooterBackground":  (0.185, 0.004, 255),
    "ModalScrim":             (0.08,  0.015, 258, 0.55),
}


def version_sombre(valeur, categorie, nom=None):
    if nom is not None and nom in SOMBRE_EXPLICITE:
        return SOMBRE_EXPLICITE[nom]
    if categorie == "fixed":
        return valeur
    L, C, H = valeur[0], valeur[1], valeur[2]
    reste = valeur[3:]
    return (clarte_sombre(L, categorie), chroma_sombre(C, categorie), H, *reste)


# ---------------------------------------------------------------------------
# Generation
# ---------------------------------------------------------------------------

RACINE = Path(__file__).parent.parent / "src" / "TimeSmart.Desktop.Avalonia" / "Themes"

ENTETE = """<!--
  GENERE PAR design/generer_palette.py - NE PAS EDITER A LA MAIN.

  Chaque couleur provient d'une valeur OKLCH de design/TimeSmart.dc.html, convertie
  en sRGB par la transformation colorimetrique exacte (autotest sur les primaires
  sRGB). Les couleurs hors gamut subissent la meme reduction de chroma qu'un
  navigateur, et non une troncature des canaux.

  La maquette n'existe qu'en clair : les valeurs sombres sont derivees des claires,
  teinte et chroma preservees, clarte retransposee selon le role de la couleur.

  Pour modifier une couleur : editer le tableau du script, puis
      python design/generer_palette.py
-->
"""


def _bloc_couleurs(entrees, largeur, indent):
    lignes = []
    for nom, hexa in entrees:
        cle = f'"{nom}Color"'
        lignes.append(f"{indent}<Color x:Key={cle:<{largeur}}>{hexa}</Color>")
    return lignes


def generer_palette():
    tokens = []
    for _, categorie, table in SECTIONS:
        for nom, valeur in table.items():
            tokens.append((nom, valeur, categorie))

    noms = [n for n, _, _ in tokens] + list(LITTERALES)
    largeur = max(len(n) for n in noms) + 8

    lignes = [ENTETE.rstrip("\n")]
    lignes.append('<ResourceDictionary xmlns="https://github.com/avaloniaui"')
    lignes.append('                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">')
    lignes.append("")
    lignes.append("    <ResourceDictionary.ThemeDictionaries>")

    for variante in ("Light", "Dark"):
        lignes.append("")
        lignes.append(f'        <ResourceDictionary x:Key="{variante}">')
        entrees = []
        for nom, (hexa, _) in LITTERALES.items():
            entrees.append((nom, hexa))
        for nom, valeur, categorie in tokens:
            v = valeur if variante == "Light" else version_sombre(valeur, categorie, nom)
            entrees.append((nom, vers_hex(*v)))
        lignes += _bloc_couleurs(entrees, largeur, " " * 12)
        lignes.append("        </ResourceDictionary>")

    lignes.append("")
    lignes.append("    </ResourceDictionary.ThemeDictionaries>")
    lignes.append("")
    lignes.append("    <!-- Les brosses lisent les couleurs de la variante active. -->")
    for nom in list(LITTERALES) + [n for n, _, _ in tokens]:
        cle = f'"{nom}Brush"'
        lignes.append(
            f"    <SolidColorBrush x:Key={cle:<{largeur}} "
            f'Color="{{DynamicResource {nom}Color}}" />'
        )

    lignes.append("")
    lignes.append("</ResourceDictionary>")
    return "\n".join(lignes) + "\n", len(tokens) + len(LITTERALES)


# Ombres colorees par l'accent. La forme vient de la maquette, la couleur du jeton
# indique. Elles doivent etre des ressources : une ombre ecrite en dur dans une vue
# resterait bleue apres un changement d'accent.
OMBRES_ACCENT = {
    "AccentLogoShadow":   ("0 6 14 -8",   "AccentGlow"),
    "AccentButtonShadow": ("0 8 18 -10",  "AccentGlow"),
    "AccentSaveShadow":   ("0 10 22 -12", "AccentGlowStrong"),
    "AccentSelectShadow": ("0 6 16 -8",   "AccentGlowSoft"),
}


def generer_accent(nom, valeur):
    clair = jetons_accent(*valeur, sombre=False)
    sombre = jetons_accent(*valeur, sombre=True)
    largeur = max(len(n) for n in list(clair) + list(OMBRES_ACCENT)) + 8

    lignes = [
        f"<!-- GENERE PAR design/generer_palette.py - NE PAS EDITER A LA MAIN. Accent : {nom}. -->",
        '<ResourceDictionary xmlns="https://github.com/avaloniaui"',
        '                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">',
        "",
        "    <ResourceDictionary.ThemeDictionaries>",
    ]
    for variante, table in (("Light", clair), ("Dark", sombre)):
        lignes.append("")
        lignes.append(f'        <ResourceDictionary x:Key="{variante}">')
        lignes += _bloc_couleurs(
            [(n, vers_hex(*v)) for n, v in table.items()], largeur, " " * 12)
        for nom_ombre, (forme, jeton) in OMBRES_ACCENT.items():
            cle = f'"{nom_ombre}"'
            hexa = vers_hex(*table[jeton])
            lignes.append(f'            <BoxShadows x:Key={cle:<{largeur}}>{forme} {hexa}</BoxShadows>')
        lignes.append("        </ResourceDictionary>")

    lignes.append("")
    lignes.append("    </ResourceDictionary.ThemeDictionaries>")
    lignes.append("")
    for n in clair:
        cle = f'"{n}Brush"'
        lignes.append(
            f"    <SolidColorBrush x:Key={cle:<{largeur}} "
            f'Color="{{DynamicResource {n}Color}}" />'
        )
    lignes.append("")
    lignes.append("</ResourceDictionary>")
    return "\n".join(lignes) + "\n"


if __name__ == "__main__":
    contenu, total = generer_palette()
    cible = RACINE / "Palette.axaml"
    cible.write_text(contenu, encoding="utf-8")
    print(f"{cible.name} : {total} couleurs x 2 variantes")

    dossier = RACINE / "Accents"
    dossier.mkdir(parents=True, exist_ok=True)
    for nom, valeur in ACCENTS.items():
        (dossier / f"{nom}.axaml").write_text(generer_accent(nom, valeur), encoding="utf-8")
    print(f"Accents/ : {len(ACCENTS)} jeux x 2 variantes")

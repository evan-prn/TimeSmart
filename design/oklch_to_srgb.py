"""Convertit les couleurs OKLCH de la maquette TimeSmart.dc.html en sRGB hexadecimal.

La maquette Claude Design exprime toutes ses couleurs en OKLCH, que ni WPF ni Avalonia
ne savent lire. Ce script fait la conversion colorimetrique exacte (OKLCH -> OKLab ->
LMS -> sRGB lineaire -> sRGB gamma) et sert a generer Themes/Palette.axaml.

Usage :
    python design/oklch_to_srgb.py            # autotest + table des couleurs de la maquette
    python design/oklch_to_srgb.py "0.45 0.13 250"   # conversion d'une valeur isolee

La conversion est exacte, pas approchee : tout ecart visuel avec la maquette vient
d'ailleurs (police, ombre, espacement), pas des couleurs.
"""

import math
import re
import sys
from collections import Counter
from pathlib import Path

MAQUETTE = Path(__file__).parent / "TimeSmart.dc.html"

# Motif CSS : oklch(L C H) ou oklch(L C H / alpha)
MOTIF = re.compile(
    r"oklch\(\s*([0-9.]+)\s+([0-9.]+)\s+([0-9.]+)\s*(?:/\s*([0-9.]+)\s*)?\)"
)


def oklch_vers_srgb(L, C, H, alpha=1.0):
    """Retourne (r, g, b, a) sur 0-255 et un booleen 'hors gamut'."""
    # OKLCH -> OKLab : la teinte est un angle en degres.
    h = math.radians(H)
    a = C * math.cos(h)
    b = C * math.sin(h)

    # OKLab -> LMS (racine cubique)
    l_ = L + 0.3963377774 * a + 0.2158037573 * b
    m_ = L - 0.1055613458 * a - 0.0638541728 * b
    s_ = L - 0.0894841775 * a - 1.2914855480 * b
    l, m, s = l_ ** 3, m_ ** 3, s_ ** 3

    # LMS -> sRGB lineaire
    r_lin = 4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s
    g_lin = -1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s
    b_lin = -0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s

    hors_gamut = any(v < -1e-4 or v > 1 + 1e-4 for v in (r_lin, g_lin, b_lin))

    def gamma(x):
        x = max(0.0, min(1.0, x))
        return 12.92 * x if x <= 0.0031308 else 1.055 * (x ** (1 / 2.4)) - 0.055

    canaux = [round(gamma(v) * 255) for v in (r_lin, g_lin, b_lin)]
    return (*canaux, round(alpha * 255), hors_gamut)


def en_gamut(L, C, H):
    *_, hors = oklch_vers_srgb(L, C, H)
    return not hors


def chroma_mappee(L, C, H):
    """Reduit la chroma jusqu'a rentrer dans sRGB, en preservant L et H.

    C'est ce que fait un navigateur (CSS Color 4, gamut mapping) pour une couleur
    hors gamut. Tronquer betement les canaux donne jusqu'a 13/255 d'ecart sur les
    couleurs saturees de la maquette, visible sur les etats de survol.
    """
    if en_gamut(L, C, H):
        return C
    bas, haut = 0.0, C
    for _ in range(60):
        milieu = (bas + haut) / 2
        if en_gamut(L, milieu, H):
            bas = milieu
        else:
            haut = milieu
    return bas


def vers_hex(L, C, H, alpha=1.0, mapper=True):
    """Format Avalonia : #RRGGBB, ou #AARRGGBB si la couleur est translucide."""
    if mapper:
        C = chroma_mappee(L, C, H)
    r, g, b, a, _ = oklch_vers_srgb(L, C, H, alpha)
    if a >= 255:
        return f"#{r:02X}{g:02X}{b:02X}"
    return f"#{a:02X}{r:02X}{g:02X}{b:02X}"


def autotest():
    """Verifie la conversion sur des valeurs de reference connues.

    Le rouge primaire sRGB vaut oklch(0.6280 0.2577 29.23) : c'est la reference
    la plus discriminante, une erreur de matrice la fait deriver visiblement.
    """
    cas = [
        ("blanc", (1.0, 0.0, 0.0), "#FFFFFF"),
        ("noir", (0.0, 0.0, 0.0), "#000000"),
        ("rouge sRGB", (0.6280, 0.2577, 29.23), "#FF0000"),
        ("vert sRGB", (0.8664, 0.2948, 142.50), "#00FF00"),
        ("bleu sRGB", (0.4520, 0.3132, 264.05), "#0000FF"),
    ]
    print("=== Autotest de conversion ===")
    ok = True
    for nom, (L, C, H), attendu in cas:
        obtenu = vers_hex(L, C, H)
        # Tolerance d'un cran sur 255 : les valeurs de reference sont arrondies a 4 decimales.
        ecart = max(
            abs(int(obtenu[i:i + 2], 16) - int(attendu[i:i + 2], 16))
            for i in (1, 3, 5)
        )
        verdict = "OK" if ecart <= 1 else "ECHEC"
        if ecart > 1:
            ok = False
        print(f"  {nom:<12} attendu {attendu}  obtenu {obtenu}  ecart {ecart}  {verdict}")
    print(f"  => {'conversion fiable' if ok else 'CONVERSION FAUSSE, ne pas utiliser'}\n")
    return ok


def table_maquette():
    """Liste toutes les couleurs distinctes de la maquette, les plus utilisees d'abord."""
    source = MAQUETTE.read_text(encoding="utf-8")
    trouvees = MOTIF.findall(source)
    compte = Counter(trouvees)

    print(f"=== {len(trouvees)} occurrences, {len(compte)} couleurs distinctes ===")
    print(f"{'occ':>4}  {'oklch':<34} {'hex':<10} gamut")
    for (sL, sC, sH, sA), n in compte.most_common():
        L, C, H = float(sL), float(sC), float(sH)
        alpha = float(sA) if sA else 1.0
        *_, hors = oklch_vers_srgb(L, C, H, alpha)
        brut = f"{sL} {sC} {sH}" + (f" / {sA}" if sA else "")
        print(f"{n:>4}  {brut:<34} {vers_hex(L, C, H, alpha):<10} {'HORS' if hors else ''}")


if __name__ == "__main__":
    if len(sys.argv) > 1:
        champs = sys.argv[1].replace("/", " ").split()
        L, C, H = float(champs[0]), float(champs[1]), float(champs[2])
        alpha = float(champs[3]) if len(champs) > 3 else 1.0
        print(vers_hex(L, C, H, alpha))
    else:
        if autotest():
            table_maquette()

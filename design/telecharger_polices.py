"""Telecharge les polices de la maquette et inspecte leur table de noms.

La maquette utilise Figtree (texte) et Geist Mono (chiffres), toutes deux sous
licence SIL Open Font License, qui autorise l'embarquement et la redistribution.
Le depot google/fonts ne publie que les versions variables ; l'API Google Fonts,
interrogee avec un agent ancien, sert des instances statiques en TrueType, plus
sures pour la selection de graisse dans Avalonia.

L'inspection de la table 'name' n'est pas cosmetique : Avalonia resout une police
par son nom de famille interne. Une famille declaree "Figtree SemiBold" ne se
selectionne pas de la meme facon qu'une famille "Figtree" de graisse 600.

Usage : python design/telecharger_polices.py
"""

import re
import struct
import urllib.request
from pathlib import Path

# Agent d'un Android 2.2 : trop ancien pour woff/woff2, Google lui sert du TrueType.
AGENT_TTF = (
    "Mozilla/5.0 (Linux; U; Android 2.2; en-us; Nexus One Build/FRF91) "
    "AppleWebKit/533.1 (KHTML, like Gecko) Version/4.0 Mobile Safari/533.1"
)

CSS = (
    "https://fonts.googleapis.com/css2"
    "?family=Figtree:wght@400;500;600;700;800"
    "&family=Geist+Mono:wght@400;500;600"
)

NOMS_GRAISSE = {
    400: "Regular", 500: "Medium", 600: "SemiBold", 700: "Bold", 800: "ExtraBold",
}

CIBLE = (
    Path(__file__).parent.parent
    / "src" / "TimeSmart.Desktop.Avalonia" / "Assets" / "Fonts"
)


def recuperer(url, agent=AGENT_TTF):
    requete = urllib.request.Request(url, headers={"User-Agent": agent})
    with urllib.request.urlopen(requete) as reponse:
        return reponse.read()


def analyser_css(css):
    """Retourne [(famille, graisse, url), ...] dans l'ordre du CSS."""
    blocs = css.split("@font-face")
    sorties = []
    for bloc in blocs[1:]:
        famille = re.search(r"font-family:\s*'([^']+)'", bloc)
        graisse = re.search(r"font-weight:\s*(\d+)", bloc)
        url = re.search(r"url\((https://[^)]+\.ttf)\)", bloc)
        if famille and graisse and url:
            sorties.append((famille.group(1), int(graisse.group(1)), url.group(1)))
    return sorties


def lire_table_noms(donnees):
    """Extrait les identifiants utiles de la table 'name' d'un fichier TrueType.

    1 = famille, 2 = sous-famille, 16 = famille typographique, 17 = sous-famille
    typographique. Les identifiants 16 et 17 existent justement quand la famille
    depasse les quatre styles du modele historique (Regular/Bold/Italic/BoldItalic).
    """
    nb_tables = struct.unpack(">H", donnees[4:6])[0]
    debut_name = None
    for i in range(nb_tables):
        base = 12 + i * 16
        etiquette = donnees[base:base + 4]
        if etiquette == b"name":
            debut_name = struct.unpack(">I", donnees[base + 8:base + 12])[0]
            break
    if debut_name is None:
        return {}

    nb_entrees = struct.unpack(">H", donnees[debut_name + 2:debut_name + 4])[0]
    offset_chaines = struct.unpack(">H", donnees[debut_name + 4:debut_name + 6])[0]
    resultat = {}
    for i in range(nb_entrees):
        base = debut_name + 6 + i * 12
        plateforme, encodage, _langue, identifiant, longueur, decalage = struct.unpack(
            ">HHHHHH", donnees[base:base + 12]
        )
        if identifiant not in (1, 2, 16, 17):
            continue
        depart = debut_name + offset_chaines + decalage
        brut = donnees[depart:depart + longueur]
        # Plateforme 3 (Windows) encode en UTF-16BE, plateforme 1 (Mac) en latin-1.
        texte = brut.decode("utf-16-be" if plateforme == 3 else "latin-1", "replace")
        resultat.setdefault(identifiant, texte)
    return resultat


def main():
    CIBLE.mkdir(parents=True, exist_ok=True)
    css = recuperer(CSS).decode("utf-8")
    polices = analyser_css(css)
    print(f"{len(polices)} fichiers a telecharger\n")

    total = 0
    print(f"{'fichier':<28} {'octets':>7}  {'nom(1)':<20} {'style(2)':<12} "
          f"{'typo(16)':<12} {'typo(17)':<10}")
    print("-" * 96)
    for famille, graisse, url in polices:
        donnees = recuperer(url)
        base = famille.replace(" ", "")
        nom_fichier = f"{base}-{NOMS_GRAISSE[graisse]}.ttf"
        (CIBLE / nom_fichier).write_bytes(donnees)
        total += len(donnees)

        noms = lire_table_noms(donnees)
        print(f"{nom_fichier:<28} {len(donnees):>7}  {noms.get(1, ''):<20} "
              f"{noms.get(2, ''):<12} {noms.get(16, '-'):<12} {noms.get(17, '-'):<10}")

    print(f"\nTotal : {total / 1024:.0f} Ko dans {CIBLE}")


if __name__ == "__main__":
    main()

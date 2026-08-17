<#
.SYNOPSIS
    Capture la fenetre d'une application en cours d'execution dans un fichier PNG.

.DESCRIPTION
    Sert la boucle de verification visuelle : compiler, lancer, capturer, comparer a
    la maquette. C'est l'absence de cette boucle qui avait fait deriver le portage WPF.

    La capture passe par PrintWindow avec PW_RENDERFULLCONTENT, seul mode qui restitue
    le contenu d'une fenetre rendue par le GPU comme celles d'Avalonia. Si le resultat
    ressort vide, le script bascule sur une copie de l'ecran apres mise au premier plan.

.PARAMETER Processus
    Nom du processus a capturer, sans extension. On cible le processus et non le titre
    de la fenetre : plusieurs applications ouvertes sur ce depot commencent par
    "TimeSmart", a commencer par l'editeur de code.

.PARAMETER Sortie
    Chemin du PNG a produire.

.EXAMPLE
    .\tools\capturer-fenetre.ps1 -Processus TimeSmart.Desktop.Avalonia -Sortie captures\actuel.png
#>
param(
    [Parameter(Mandatory = $true)][string]$Processus,
    [Parameter(Mandatory = $true)][string]$Sortie
)

Add-Type -AssemblyName System.Drawing

$signature = @'
using System;
using System.Runtime.InteropServices;

public class NatifFenetre
{
    [DllImport("user32.dll")]
    public static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hwnd, int cmd);

    [DllImport("user32.dll")]
    public static extern bool SetProcessDPIAware();

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }
}
'@

if (-not ('NatifFenetre' -as [type])) { Add-Type -TypeDefinition $signature }

# Sans cela, Windows virtualise les coordonnees pour ce script : GetWindowRect renvoie
# une taille divisee par le facteur d'echelle, alors que PrintWindow dessine la fenetre
# a sa taille reelle. Le resultat est une capture recadree sur le coin superieur gauche,
# ce qui donne l'illusion d'une fenetre trop grande pour l'ecran.
[NatifFenetre]::SetProcessDPIAware() | Out-Null

$cible = Get-Process -Name $Processus -ErrorAction SilentlyContinue |
    Where-Object { $_.MainWindowHandle -ne 0 } |
    Select-Object -First 1

if (-not $cible) {
    Write-Error "Aucun processus '$Processus' avec une fenetre visible."
    exit 1
}

$hwnd = $cible.MainWindowHandle
[NatifFenetre]::ShowWindow($hwnd, 9) | Out-Null   # SW_RESTORE
[NatifFenetre]::SetForegroundWindow($hwnd) | Out-Null
Start-Sleep -Milliseconds 700

$rect = New-Object NatifFenetre+RECT
[NatifFenetre]::GetWindowRect($hwnd, [ref]$rect) | Out-Null
$largeur = $rect.Right - $rect.Left
$hauteur = $rect.Bottom - $rect.Top

if ($largeur -le 0 -or $hauteur -le 0) {
    Write-Error "Dimensions de fenetre invalides : $largeur x $hauteur"
    exit 1
}

function Test-ImageVide([System.Drawing.Bitmap]$image) {
    # Un PrintWindow qui echoue rend une surface uniforme : on echantillonne
    # une grille de points et on regarde s'il existe au moins deux teintes.
    $reference = $image.GetPixel(0, 0)
    for ($x = 0; $x -lt $image.Width; $x += [Math]::Max(1, [int]($image.Width / 20))) {
        for ($y = 0; $y -lt $image.Height; $y += [Math]::Max(1, [int]($image.Height / 20))) {
            $p = $image.GetPixel($x, $y)
            if ($p.R -ne $reference.R -or $p.G -ne $reference.G -or $p.B -ne $reference.B) {
                return $false
            }
        }
    }
    return $true
}

$image = New-Object System.Drawing.Bitmap $largeur, $hauteur
$graphique = [System.Drawing.Graphics]::FromImage($image)
$hdc = $graphique.GetHdc()
$ok = [NatifFenetre]::PrintWindow($hwnd, $hdc, 2)   # PW_RENDERFULLCONTENT
$graphique.ReleaseHdc($hdc)
$graphique.Dispose()

$methode = 'PrintWindow'
if (-not $ok -or (Test-ImageVide $image)) {
    $image.Dispose()
    $image = New-Object System.Drawing.Bitmap $largeur, $hauteur
    $graphique = [System.Drawing.Graphics]::FromImage($image)
    $graphique.CopyFromScreen($rect.Left, $rect.Top, 0, 0, $image.Size)
    $graphique.Dispose()
    $methode = 'CopyFromScreen'
}

$dossier = Split-Path -Parent $Sortie
if ($dossier -and -not (Test-Path $dossier)) { New-Item -ItemType Directory -Force $dossier | Out-Null }

$image.Save($Sortie, [System.Drawing.Imaging.ImageFormat]::Png)
$image.Dispose()

Write-Output "$Sortie ($largeur x $hauteur, $methode)"

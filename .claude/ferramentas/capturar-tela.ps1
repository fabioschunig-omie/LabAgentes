# Captura uma pagina em PNG com o Edge sem janela. Nao clica nem digita.
# Uso: capturar-tela.ps1 <arquivo.html[#estado] ou http://localhost...> <nome.png> [largura] [altura]
# A imagem e gravada em artifacts/telas, que o Git ignora.
param(
    [Parameter(Mandatory)][string]$Pagina,
    [Parameter(Mandatory)][ValidatePattern('^[\w.-]+\.png$')][string]$Nome,
    # Abaixo de 500 o Edge usa 500 mesmo assim e corta a imagem.
    [ValidateRange(500, 3840)][int]$Largura = 1280,
    [ValidateRange(200, 4000)][int]$Altura = 900
)
$ErrorActionPreference = 'Stop'

$raiz = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$edge = "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe"
if (-not (Test-Path $edge)) { throw "Edge nao encontrado em '$edge'." }

if ($Pagina -notmatch '^https?://') {
    $caminho, $estado = $Pagina -split '#', 2
    $arquivo = (Resolve-Path (Join-Path $raiz $caminho)).Path
    $Pagina = ([Uri]$arquivo).AbsoluteUri
    if ($estado) { $Pagina += "#$estado" }
}

$pasta = Join-Path $raiz 'artifacts\telas'
$null = New-Item -ItemType Directory -Force $pasta
$imagem = Join-Path $pasta $Nome
if (Test-Path $imagem) { Remove-Item $imagem }

# O Edge as vezes trava ao iniciar. Uma captura normal leva cerca de 4 segundos.
$Tentativas = 3
$LimiteMs = 12000
for ($i = 1; $i -le $Tentativas -and -not (Test-Path $imagem); $i++) {
    # Perfil proprio e descartavel: nao toca no Edge do usuario e permite capturas em paralelo.
    $perfil = Join-Path ([IO.Path]::GetTempPath()) "labagentes-edge-$([Guid]::NewGuid())"
    $argumentos = @(
        '--headless=new', '--disable-gpu', '--no-first-run', '--hide-scrollbars',
        "--user-data-dir=`"$perfil`"", "--window-size=$Largura,$Altura",
        '--virtual-time-budget=3000', "--screenshot=`"$imagem`"", "`"$Pagina`""
    )
    try {
        $processo = Start-Process $edge $argumentos -PassThru -WindowStyle Hidden
        if (-not $processo.WaitForExit($LimiteMs)) {
            # Encerra so este Edge e os processos que ele abriu.
            $null = cmd.exe /d /c "taskkill /PID $($processo.Id) /T /F 2>&1"
            Start-Sleep -Milliseconds 500
            # A imagem pode estar incompleta.
            if (Test-Path $imagem) { Remove-Item $imagem }
        }
    }
    finally {
        Remove-Item $perfil -Recurse -Force -ErrorAction SilentlyContinue
    }
}

if (-not (Test-Path $imagem)) { throw "A captura de '$Pagina' nao gerou imagem em $Tentativas tentativas." }
Write-Output $imagem

# SubagentStop (desenvolvedor|testador): so deixa o agente encerrar com o projeto saudavel.
#   desenvolvedor: build e testes precisam passar.
#   testador: so o build, porque um teste falhando pode ser justamente o bug encontrado.
# Depois de $LimiteBloqueios devolucoes, libera para nao prender o agente em um ciclo.
$LimiteBloqueios = 3
[Console]::OutputEncoding = New-Object Text.UTF8Encoding($false)

$leitor = New-Object IO.StreamReader([Console]::OpenStandardInput(), [Text.Encoding]::UTF8)
$entrada = $leitor.ReadToEnd() | ConvertFrom-Json

# O agente parou para pedir uma decisao: o trabalho pode estar legitimamente incompleto.
if ("$($entrada.last_assistant_message)" -match '^\W*DECIS.O NECESS.RIA') { exit 0 }

$comando = if ($entrada.agent_type -eq 'testador') { 'build' } else { 'test' }
$id = "$($entrada.agent_id)" -replace '[^\w-]', ''
$contador = Join-Path ([IO.Path]::GetTempPath()) "labagentes-$id.txt"

Set-Location $env:CLAUDE_PROJECT_DIR
$saida = cmd.exe /d /c ".\dotnet.cmd $comando --nologo -v quiet 2>&1"
if ($LASTEXITCODE -eq 0) {
    Remove-Item $contador -ErrorAction SilentlyContinue
    exit 0
}

$bloqueios = 0
if (Test-Path $contador) { $bloqueios = [int](Get-Content $contador) }
if ($bloqueios -ge $LimiteBloqueios) {
    Remove-Item $contador
    exit 0
}
Set-Content $contador ($bloqueios + 1)

$resumo = ($saida | Select-Object -Last 40) -join "`n"
[Console]::Error.WriteLine("Verificacao $($bloqueios + 1) de ${LimiteBloqueios}: 'dotnet $comando' falhou. Corrija a causa e atualize seu relatorio.`n$resumo")
exit 2

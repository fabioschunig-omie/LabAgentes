# PreToolUse (Edit|Write): garante que cada subagente so altere o que cabe ao seu papel.
# A sessao principal (orquestrador e usuario) nao passa por estas restricoes.
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = New-Object Text.UTF8Encoding($false)

function Block-Edicao([string]$Motivo) {
    [Console]::Error.WriteLine($Motivo)
    exit 2
}

try {
    $leitor = New-Object IO.StreamReader([Console]::OpenStandardInput(), [Text.Encoding]::UTF8)
    $entrada = $leitor.ReadToEnd() | ConvertFrom-Json
    $agente = $entrada.agent_type
    if (-not $agente) { exit 0 }

    $raiz = [IO.Path]::GetFullPath($env:CLAUDE_PROJECT_DIR).TrimEnd('\') + '\'
    $arquivo = $entrada.tool_input.file_path
    if (-not [IO.Path]::IsPathRooted($arquivo)) { $arquivo = Join-Path $entrada.cwd $arquivo }
    $arquivo = [IO.Path]::GetFullPath($arquivo)
}
catch {
    Block-Edicao "Trava de papeis: nao foi possivel validar a edicao ($($_.Exception.Message))."
}

if (-not $arquivo.StartsWith($raiz, [StringComparison]::OrdinalIgnoreCase)) {
    Block-Edicao 'Trava de papeis: subagentes so alteram arquivos dentro do projeto.'
}
$relativo = $arquivo.Substring($raiz.Length).Replace('\', '/')

if ($relativo -match '^(\.claude/|\.git/|CLAUDE\.md$|dotnet\.cmd$|docs/demandas/)') {
    Block-Edicao "Trava de papeis: '$relativo' pertence ao orquestrador. Relate a necessidade em vez de editar."
}
if ($agente -eq 'testador' -and $relativo -notmatch '^tests/') {
    Block-Edicao "Trava de papeis: o testador so altera tests/. Se '$relativo' tem defeito, responda com BUG ENCONTRADO."
}
if ($agente -eq 'designer' -and $relativo -notmatch '^docs/prototipos/') {
    Block-Edicao "Trava de papeis: o designer so altera docs/prototipos/. Relate a necessidade em vez de editar '$relativo'."
}
if ($agente -ne 'designer' -and $relativo -match '^docs/prototipos/') {
    Block-Edicao "Trava de papeis: '$relativo' e o prototipo aprovado e so o designer o altera. Relate a divergencia em vez de editar."
}
exit 0

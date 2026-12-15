$ErrorActionPreference = "Stop"
$out = "P:\Unity\Special\LocalizationWork\lists.json"

function Get-Indent([string]$line) {
    $n = 0
    foreach ($ch in $line.ToCharArray()) {
        if ($ch -eq ' ') { $n++ } else { break }
    }
    return $n
}

function Decode-Quoted([string]$inner) {
    $sb = New-Object System.Text.StringBuilder
    for ($i = 0; $i -lt $inner.Length; $i++) {
        $c = $inner[$i]
        if ($c -ne '\') { [void]$sb.Append($c); continue }
        if ($i + 1 -ge $inner.Length) { break }
        $n = $inner[$i + 1]
        switch ($n) {
            'n' { [void]$sb.Append("`n"); $i++; continue }
            'r' { [void]$sb.Append("`r"); $i++; continue }
            't' { [void]$sb.Append("`t"); $i++; continue }
            '\' { [void]$sb.Append('\'); $i++; continue }
            '"' { [void]$sb.Append('"'); $i++; continue }
            'u' {
                if ($i + 5 -lt $inner.Length) {
                    $hex = $inner.Substring($i + 2, 4)
                    $code = 0
                    if ([int]::TryParse($hex, [Globalization.NumberStyles]::HexNumber, [Globalization.CultureInfo]::InvariantCulture, [ref]$code)) {
                        [void]$sb.Append([char]$code)
                        $i += 5
                        continue
                    }
                }
                [void]$sb.Append($c)
            }
            default { [void]$sb.Append($c) }
        }
    }
    return $sb.ToString()
}

function Test-DoubleQuoteClosed([string]$acc) {
    $escaped = $false
    for ($k = 1; $k -lt $acc.Length; $k++) {
        $ch = $acc[$k]
        if ($escaped) { $escaped = $false; continue }
        if ($ch -eq '\') { $escaped = $true; continue }
        if ($ch -eq '"') { return $true }
    }
    return $false
}

function Read-Item($lines, [ref]$index, [int]$dashIndent) {
    $line = $lines[$index.Value]
    $dash = $line.IndexOf('-')
    $rest = $line.Substring($dash + 1).TrimStart()
    if ($rest.StartsWith('"')) {
        $acc = $rest
        while (-not (Test-DoubleQuoteClosed $acc)) {
            if ($index.Value + 1 -ge $lines.Count) { break }
            $index.Value++
            $acc += " " + $lines[$index.Value].TrimStart()
        }
        $end = $acc.LastIndexOf('"')
        if ($end -gt 0) { return (Decode-Quoted $acc.Substring(1, $end - 1)) }
        return $acc
    }
    if ($rest.StartsWith("'")) {
        $acc = $rest
        while ((($acc.Length - $acc.Replace("'", "").Length) % 2) -ne 0) {
            if ($index.Value + 1 -ge $lines.Count) { break }
            $index.Value++
            $acc += " " + $lines[$index.Value].TrimStart()
        }
        if ($acc.StartsWith("'") -and $acc.EndsWith("'") -and $acc.Length -ge 2) {
            return $acc.Substring(1, $acc.Length - 2).Replace("''", "'")
        }
        return $acc.Trim("'")
    }
    $parts = New-Object System.Collections.Generic.List[string]
    if ($rest -ne "") { $parts.Add($rest.TrimEnd()) }
    while ($index.Value + 1 -lt $lines.Count) {
        $next = $lines[$index.Value + 1]
        if ($next.Trim() -eq "") { break }
        $ind = Get-Indent $next
        if ($ind -le $dashIndent) { break }
        if ($next.TrimStart().StartsWith("- ")) { break }
        $index.Value++
        $parts.Add($next.Trim())
    }
    return ($parts -join " ")
}

function Read-Sequence($lines, [ref]$index) {
    $line = $lines[$index.Value]
    $colon = $line.IndexOf(':')
    $rest = $line.Substring($colon + 1).Trim()
    $items = New-Object System.Collections.Generic.List[string]
    if ($rest -eq "[]") { return $items }
    $indent = Get-Indent $line
    while ($index.Value + 1 -lt $lines.Count) {
        $next = $lines[$index.Value + 1]
        if ($next.Trim() -eq "") { break }
        $ind = Get-Indent $next
        if (-not $next.TrimStart().StartsWith("-")) { break }
        if ($ind -lt $indent) { break }
        $index.Value++
        $items.Add((Read-Item $lines $index $ind))
    }
    return $items
}

function Read-PlainValue($lines, [ref]$index) {
    $line = $lines[$index.Value]
    $mark = $line.IndexOf("value:")
    if ($mark -lt 0) { return "" }
    $rest = $line.Substring($mark + 6).TrimStart()
    $indent = Get-Indent $line
    if ($rest.StartsWith('"')) {
        $acc = $rest
        while (-not (Test-DoubleQuoteClosed $acc)) {
            if ($index.Value + 1 -ge $lines.Count) { break }
            $index.Value++
            $acc += " " + $lines[$index.Value].TrimStart()
        }
        $end = $acc.LastIndexOf('"')
        if ($end -gt 0) { return (Decode-Quoted $acc.Substring(1, $end - 1)) }
        return $acc
    }
    if ($rest.StartsWith("'")) {
        $acc = $rest
        while ((($acc.Length - $acc.Replace("'", "").Length) % 2) -ne 0) {
            if ($index.Value + 1 -ge $lines.Count) { break }
            $index.Value++
            $acc += " " + $lines[$index.Value].TrimStart()
        }
        if ($acc.StartsWith("'") -and $acc.EndsWith("'") -and $acc.Length -ge 2) {
            return $acc.Substring(1, $acc.Length - 2).Replace("''", "'")
        }
        return $acc.Trim("'")
    }
    $parts = New-Object System.Collections.Generic.List[string]
    if ($rest -ne "") { $parts.Add($rest.TrimEnd()) }
    while ($index.Value + 1 -lt $lines.Count) {
        $next = $lines[$index.Value + 1]
        if ($next.Trim() -eq "") { break }
        $ind = Get-Indent $next
        if ($ind -le $indent) { break }
        if ($next.TrimStart().StartsWith("objectReference:")) { break }
        $index.Value++
        $parts.Add($next.Trim())
    }
    return ($parts -join " ")
}

function Add-Zip($entries, $group, $ruList, $enList, $idList, $source) {
    $n = [Math]::Max($ruList.Count, [Math]::Max($enList.Count, $idList.Count))
    for ($k = 0; $k -lt $n; $k++) {
        $ru = if ($k -lt $ruList.Count) { [string]$ruList[$k] } else { "" }
        $en = if ($k -lt $enList.Count) { [string]$enList[$k] } else { "" }
        $idn = if ($k -lt $idList.Count) { [string]$idList[$k] } else { "" }
        if ($ru.Trim() -or $en.Trim() -or $idn.Trim()) {
            $entries.Add([ordered]@{ group = $group; ru = $ru.Trim(); en = $en.Trim(); id = $idn.Trim(); source = $source })
        }
    }
}

$entries = New-Object System.Collections.Generic.List[object]

$player = "P:\Unity\Special\Assets\Prefabs\Other\Player.prefab"
$plines = [IO.File]::ReadAllText($player) -split "`r?`n", -1
$death = @{ ru = $null; en = $null; id = $null }
for ($i = 0; $i -lt $plines.Length; $i++) {
    $trim = $plines[$i].Trim()
    $slot = $null
    if ($trim.StartsWith("texts:")) { $slot = "ru" }
    elseif ($trim.StartsWith("engTexts:")) { $slot = "en" }
    elseif ($trim.StartsWith("indonesianTexts:")) { $slot = "id" }
    if ($null -eq $slot) { continue }
    $ref = [ref]$i
    $death[$slot] = Read-Sequence $plines $ref
    $i = $ref.Value
}
if ($death.ru -or $death.en -or $death.id) {
    $empty = New-Object System.Collections.Generic.List[string]
    Add-Zip $entries "death" $(if ($death.ru) { $death.ru } else { $empty }) $(if ($death.en) { $death.en } else { $empty }) $(if ($death.id) { $death.id } else { $empty }) "Player.prefab"
}

$trainPath = "P:\Unity\Special\Assets\Prefabs\Other\Training Window.prefab"
$tlines = [IO.File]::ReadAllText($trainPath) -split "`r?`n", -1
$parts = New-Object System.Collections.Generic.List[object]
$start = -1
for ($i = 0; $i -lt $tlines.Length; $i++) {
    if ($tlines[$i].Trim() -eq "trainingParts:") { $start = $i; break }
}
if ($start -ge 0) {
    $baseIndent = Get-Indent $tlines[$start]
    $current = $null
    for ($i = $start + 1; $i -lt $tlines.Length; $i++) {
        $line = $tlines[$i]
        $trim = $line.Trim()
        if ($trim -eq "") { continue }
        $ind = Get-Indent $line
        if ($ind -lt $baseIndent) { break }
        if ($ind -eq $baseIndent -and -not $trim.StartsWith("-")) { break }
        $ref = [ref]$i
        if ($trim.StartsWith("- Description:")) {
            $current = @{ ru = (New-Object System.Collections.Generic.List[string]); en = (New-Object System.Collections.Generic.List[string]); id = (New-Object System.Collections.Generic.List[string]) }
            $parts.Add($current)
            $current.ru = Read-Sequence $tlines $ref
            $i = $ref.Value
        }
        elseif ($null -ne $current -and $trim.StartsWith("EngDescription:")) {
            $current.en = Read-Sequence $tlines $ref
            $i = $ref.Value
        }
        elseif ($null -ne $current -and $trim.StartsWith("IndonesianDescription:")) {
            $current.id = Read-Sequence $tlines $ref
            $i = $ref.Value
        }
    }
}

Write-Output "prefab training parts: $($parts.Count) first ru: $($parts[0].ru.Count)"
$rx = [regex]'trainingParts\.Array\.data\[(\d+)\]\.(Description|EngDescription|IndonesianDescription)\.Array\.data\[(\d+)\]'
$sceneFiles = Get-ChildItem "P:\Unity\Special\Assets\Scenes" -Filter *.unity -File
foreach ($scene in $sceneFiles) {
    $text = [IO.File]::ReadAllText($scene.FullName)
    if ($text.IndexOf("trainingParts.Array.data[") -lt 0) { continue }
    $lines = $text -split "`r?`n", -1
    $copy = New-Object System.Collections.Generic.List[object]
    foreach ($p in $parts) {
        $ru = New-Object System.Collections.Generic.List[string]
        $en = New-Object System.Collections.Generic.List[string]
        $idn = New-Object System.Collections.Generic.List[string]
        foreach ($s in $p.ru) { $ru.Add([string]$s) }
        foreach ($s in $p.en) { $en.Add([string]$s) }
        foreach ($s in $p.id) { $idn.Add([string]$s) }
        $copy.Add(@{ ru = $ru; en = $en; id = $idn })
    }
    $hits = 0
    for ($i = 0; $i -lt $lines.Length; $i++) {
        $m = $rx.Match($lines[$i])
        if (-not $m.Success) { continue }
        $pi = [int]$m.Groups[1].Value
        $field = $m.Groups[2].Value
        $li = [int]$m.Groups[3].Value
        while ($copy.Count -le $pi) {
            $copy.Add(@{
                ru = New-Object System.Collections.Generic.List[string]
                en = New-Object System.Collections.Generic.List[string]
                id = New-Object System.Collections.Generic.List[string]
            })
        }
        $slot = "ru"
        if ($field -eq "EngDescription") { $slot = "en" }
        elseif ($field -eq "IndonesianDescription") { $slot = "id" }
        $j = $i
        $value = ""
        while ($j + 1 -lt $lines.Length) {
            $j++
            if ($lines[$j].TrimStart().StartsWith("value:")) {
                $ref = [ref]$j
                $value = Read-PlainValue $lines $ref
                $i = $ref.Value
                break
            }
            if ($lines[$j].Contains("propertyPath:")) { break }
        }
        $list = $copy[$pi][$slot]
        while ($list.Count -le $li) { $list.Add("") }
        $list[$li] = $value
        $hits++
    }
    if ($hits -eq 0) { continue }
    foreach ($p in $copy) {
        Add-Zip $entries "train" $p.ru $p.en $p.id $scene.Name
    }
    Write-Output "$($scene.Name) training overrides $hits parts $($copy.Count)"
}

$json = $entries | ConvertTo-Json -Depth 4
if ($entries.Count -eq 0) { $json = "[]" }
elseif ($entries.Count -eq 1) { $json = "[`n$json`n]" }
[IO.File]::WriteAllText($out, $json, [Text.UTF8Encoding]::new($false))
Write-Output "list entries: $($entries.Count)"

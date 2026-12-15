$ErrorActionPreference = "Stop"
$root = "P:\Unity\Special\Assets"
$outDir = "P:\Unity\Special\LocalizationWork"

$suffixes = @(
    @{ group = "npcMale"; slot = "id"; name = "indonesianMaleNPCText" },
    @{ group = "npcMale"; slot = "en"; name = "engMaleNPCText" },
    @{ group = "npcMale"; slot = "ru"; name = "maleNPCText" },
    @{ group = "npcFemale"; slot = "id"; name = "indonesianFemaleNPCText" },
    @{ group = "npcFemale"; slot = "en"; name = "engFemaleNPCText" },
    @{ group = "npcFemale"; slot = "ru"; name = "femaleNPCText" },
    @{ group = "answerFemale"; slot = "id"; name = "IndonesianFemaleText" },
    @{ group = "answerFemale"; slot = "en"; name = "EngFemaleText" },
    @{ group = "answerFemale"; slot = "ru"; name = "FemaleText" },
    @{ group = "answer"; slot = "id"; name = "IndonesianText" },
    @{ group = "answer"; slot = "en"; name = "EngText" },
    @{ group = "answer"; slot = "ru"; name = "Text" },
    @{ group = "itemDesc"; slot = "en"; name = "englishItemDescription" },
    @{ group = "itemDesc"; slot = "id"; name = "indonesianItemDescription" },
    @{ group = "itemDesc"; slot = "ru"; name = "itemDescription" },
    @{ group = "itemName"; slot = "en"; name = "englishItemName" },
    @{ group = "itemName"; slot = "id"; name = "indonesianItemName" },
    @{ group = "itemName"; slot = "ru"; name = "itemName" },
    @{ group = "perkDesc"; slot = "id"; name = "indonesianPerkDescription" },
    @{ group = "perkDesc"; slot = "en"; name = "engPerkDescription" },
    @{ group = "perkDesc"; slot = "ru"; name = "perkDescription" },
    @{ group = "perkName"; slot = "id"; name = "indonesianPerkName" },
    @{ group = "perkName"; slot = "en"; name = "engPerkName" },
    @{ group = "perkName"; slot = "ru"; name = "perkName" },
    @{ group = "iconDesc"; slot = "id"; name = "indonesianDescriptionIcon" },
    @{ group = "iconDesc"; slot = "en"; name = "engDescriptionIcon" },
    @{ group = "iconDesc"; slot = "ru"; name = "descriptionIcon" },
    @{ group = "iconName"; slot = "id"; name = "indonesianNameIcon" },
    @{ group = "iconName"; slot = "en"; name = "engNameIcon" },
    @{ group = "iconName"; slot = "ru"; name = "nameIcon" },
    @{ group = "desc"; slot = "id"; name = "indonesianDescription" },
    @{ group = "desc"; slot = "en"; name = "engDescription" },
    @{ group = "desc"; slot = "ru"; name = "ruDescription" },
    @{ group = "desc"; slot = "ru"; name = "description" },
    @{ group = "skillName"; slot = "id"; name = "indonesianName" },
    @{ group = "skillName"; slot = "en"; name = "engName" },
    @{ group = "skillName"; slot = "ru"; name = "ruName" },
    @{ group = "charName"; slot = "id"; name = "indonesianCharacterName" },
    @{ group = "charName"; slot = "en"; name = "engCharacterName" },
    @{ group = "charName"; slot = "ru"; name = "characterName" },
    @{ group = "locName"; slot = "id"; name = "indonesianLocationName" },
    @{ group = "locName"; slot = "en"; name = "engLocationName" },
    @{ group = "locName"; slot = "ru"; name = "locationName" },
    @{ group = "questDesc"; slot = "id"; name = "IndonesianDescription" },
    @{ group = "questDesc"; slot = "en"; name = "EnglishDescription" },
    @{ group = "questDesc"; slot = "ru"; name = "Description" },
    @{ group = "questName"; slot = "id"; name = "IndonesianName" },
    @{ group = "questName"; slot = "en"; name = "EnglishName" },
    @{ group = "questName"; slot = "ru"; name = "Name" },
    @{ group = "ui"; slot = "id"; name = "indonesianText" },
    @{ group = "ui"; slot = "en"; name = "engText" },
    @{ group = "ui"; slot = "ru"; name = "ruText" }
)

function Get-Indent([string]$line) {
    $n = 0
    foreach ($ch in $line.ToCharArray()) {
        if ($ch -eq ' ') { $n++ } else { break }
    }
    return $n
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

function Decode-Quoted([string]$inner) {
    $sb = New-Object System.Text.StringBuilder
    for ($i = 0; $i -lt $inner.Length; $i++) {
        $c = $inner[$i]
        if ($c -ne '\') {
            [void]$sb.Append($c)
            continue
        }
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

function Read-Scalar($lines, [ref]$index, [int]$keyIndent) {
    $line = $lines[$index.Value]
    $colon = $line.IndexOf(':')
    if ($colon -lt 0) { return "" }
    $rest = $line.Substring($colon + 1)
    if ($rest.StartsWith(" ")) { $rest = $rest.Substring(1) }

    if ($rest -eq "" -or $rest -eq " " ) { return "" }

    if ($rest.StartsWith('"')) {
        $acc = $rest
        while (-not (Test-DoubleQuoteClosed $acc)) {
            if ($index.Value + 1 -ge $lines.Count) { break }
            $index.Value++
            $acc += " " + $lines[$index.Value].TrimStart()
        }
        $end = $acc.LastIndexOf('"')
        if ($end -gt 0) {
            return Decode-Quoted $acc.Substring(1, $end - 1)
        }
        return $acc
    }

    if ($rest.StartsWith("'")) {
        $acc = $rest
        while ((($acc.Length - $acc.Replace("'", "").Length) % 2) -ne 0) {
            if ($index.Value + 1 -ge $lines.Count) { break }
            $index.Value++
            $acc += " " + $lines[$index.Value].TrimStart()
        }
        if ($acc.Length -ge 2 -and $acc.StartsWith("'") -and $acc.EndsWith("'")) {
            return $acc.Substring(1, $acc.Length - 2).Replace("''", "'")
        }
        return $acc.Trim("'")
    }

    $parts = New-Object System.Collections.Generic.List[string]
    $parts.Add($rest.TrimEnd())
    while ($index.Value + 1 -lt $lines.Count) {
        $next = $lines[$index.Value + 1]
        if ($next.Trim() -eq "") { break }
        $ind = Get-Indent $next
        if ($ind -le $keyIndent) { break }
        $index.Value++
        $parts.Add($next.Trim())
    }
    return ($parts -join " ")
}

function Match-Suffix([string]$path) {
    foreach ($s in $suffixes) {
        $name = [string]$s.name
        if ($path.Equals($name, [StringComparison]::Ordinal)) { return $s }
        $dot = "." + $name
        if ($path.EndsWith($dot, [StringComparison]::Ordinal)) { return $s }
    }
    return $null
}

function New-Triple([string]$group, [string]$source) {
    return [ordered]@{ group = $group; ru = ""; en = ""; id = ""; source = $source }
}

$files = @()
$files += Get-ChildItem -Path "$root\Scenes" -Recurse -Include *.unity,*.prefab -File
$files += Get-ChildItem -Path "$root\Prefabs" -Recurse -Include *.unity,*.prefab -File
Write-Output "scanning $($files.Count) files"
$sw = [Diagnostics.Stopwatch]::StartNew()
$triples = New-Object System.Collections.Generic.List[object]
$modCount = 0
$inlineCount = 0

foreach ($file in $files) {
    $head = [System.IO.File]::ReadAllText($file.FullName, [Text.UTF8Encoding]::new($false))
    if ($head.Length -gt 0 -and [int][char]$head[0] -eq 0xFEFF) { $head = $head.Substring(1) }
    if (-not $head.StartsWith("%YAML")) { continue }
    $lines = $head -split "`r?`n", -1
    $rel = $file.FullName.Substring($root.Length)
    Write-Output $rel
    $head = $null

    $open = @{}
    $currentTarget = ""
    $itemIndent = -1

    for ($i = 0; $i -lt $lines.Length; $i++) {
        $line = $lines[$i]
        $trim = $line.Trim()

        if ($trim.StartsWith("propertyPath:")) {
            $path = $trim.Substring("propertyPath:".Length).Trim().Trim("'").Trim('"')
            $matched = Match-Suffix $path
            if ($null -eq $matched) { continue }
            if ($i + 1 -ge $lines.Length) { continue }
            $valueLine = $lines[$i + 1]
            if ($valueLine.TrimStart().StartsWith("value:") -eq $false) { continue }
            $vi = $i + 1
            $ref = [ref]$vi
            $indent = Get-Indent $valueLine
            $text = Read-Scalar $lines $ref $indent
            $i = $vi

            $prefix = $path
            $suffixName = $matched.name
            if ($path.EndsWith("." + $suffixName)) {
                $prefix = $path.Substring(0, $path.Length - $suffixName.Length - 1)
            } else {
                $prefix = ""
            }
            $key = $currentTarget + "|" + $matched.group + "|" + $prefix
            if (-not $open.ContainsKey($key)) {
                $open[$key] = New-Triple $matched.group $rel
            }
            $open[$key][$matched.slot] = $text
            $modCount++
            continue
        }

        if ($trim.StartsWith("- target:")) {
            $currentTarget = $trim
            continue
        }

        if ($trim -eq "---" -or $trim.StartsWith("--- ")) {
            foreach ($k in @($open.Keys)) {
                $t = $open[$k]
                if ($t.ru -or $t.en -or $t.id) { $triples.Add($t) }
            }
            $open = @{}
            $currentTarget = ""
            $itemIndent = -1
            continue
        }

        $indent = Get-Indent $line
        if ($itemIndent -ge 0 -and $indent -lt $itemIndent) { $itemIndent = -1 }
        if ($line.TrimStart().StartsWith("- ")) { $itemIndent = $indent }
        $bucketIndent = $indent
        if ($itemIndent -ge 0 -and $indent -ge $itemIndent) { $bucketIndent = $itemIndent }
        $content = $line.TrimStart()
        if ($content.StartsWith("- ")) { $content = $content.Substring(2) }
        $colon = $content.IndexOf(':')
        if ($colon -le 0) { continue }
        $keyName = $content.Substring(0, $colon)
        if ($keyName -match '\s') { continue }
        $matched = Match-Suffix $keyName
        if ($null -eq $matched) { continue }
        if (-not $keyName.Equals([string]$matched.name, [StringComparison]::Ordinal)) { continue }

        $ref = [ref]$i
        $text = Read-Scalar $lines $ref $indent
        $i = $ref.Value

        $bucket = "inline|" + $matched.group + "|" + $bucketIndent
        if ($matched.slot -eq "ru" -and $open.ContainsKey($bucket) -and $open[$bucket].ru) {
            $triples.Add($open[$bucket])
            $inlineCount++
            $open.Remove($bucket)
        }
        if (-not $open.ContainsKey($bucket)) {
            $open[$bucket] = New-Triple $matched.group $rel
        }
        $open[$bucket][$matched.slot] = $text
    }

    foreach ($k in @($open.Keys)) {
        $t = $open[$k]
        if ($t.ru -or $t.en -or $t.id) {
            $triples.Add($t)
            if ($k.StartsWith("inline|")) { $inlineCount++ }
        }
    }
}

$unique = @{}
foreach ($t in $triples) {
    $ru = if ($null -eq $t.ru) { "" } else { [string]$t.ru }
    $en = if ($null -eq $t.en) { "" } else { [string]$t.en }
    $id = if ($null -eq $t.id) { "" } else { [string]$t.id }
    $ru = $ru.Trim()
    $en = $en.Trim()
    $id = $id.Trim()
    if ($ru -eq "" -and $en -eq "" -and $id -eq "") { continue }
    $idKey = $t.group + [char]0x1f + $ru + [char]0x1f + $en + [char]0x1f + $id
    if (-not $unique.ContainsKey($idKey)) {
        $unique[$idKey] = [ordered]@{
            group = $t.group
            ru = $ru
            en = $en
            id = $id
            count = 0
            source = $t.source
        }
    }
    $unique[$idKey].count++
}

$entries = @($unique.Values | Sort-Object group, en, ru)

function Has-Cyr([string]$s) { return $s -match '[\u0400-\u04FF]' }
function Has-Lat([string]$s) { return $s -match '[A-Za-z]' }

$missingEn = @($entries | Where-Object { $_.ru -and -not $_.en })
$missingRu = @($entries | Where-Object { $_.en -and -not $_.ru })
$missingId = @($entries | Where-Object { ($_.ru -or $_.en) -and -not $_.id })
$enCyr = @($entries | Where-Object { $_.en -and (Has-Cyr $_.en) })
$idCyr = @($entries | Where-Object { $_.id -and (Has-Cyr $_.id) })
$sameEnId = @($entries | Where-Object { $_.en -and $_.id -and $_.en -eq $_.id -and $_.en.Length -gt 12 })
$ruEqualsEn = @($entries | Where-Object { $_.ru -and $_.en -and $_.ru -eq $_.en -and (Has-Lat $_.ru) -and -not (Has-Cyr $_.ru) -and $_.ru.Length -gt 8 })

$byGroup = $entries | ForEach-Object { [string]$_.group } | Group-Object | Sort-Object Name | ForEach-Object { "{0}: {1}" -f $_.Name, $_.Count }

$report = @()
$report += "files: $($files.Count)"
$report += "raw triples: $($triples.Count)"
$report += "mod field hits: $modCount"
$report += "unique: $($entries.Count)"
$report += "missing english: $($missingEn.Count)"
$report += "missing russian: $($missingRu.Count)"
$report += "missing indonesian: $($missingId.Count)"
$report += "english contains cyrillic: $($enCyr.Count)"
$report += "indonesian contains cyrillic: $($idCyr.Count)"
$report += "indonesian equals english (len>12): $($sameEnId.Count)"
$report += "russian equals english latin (len>8): $($ruEqualsEn.Count)"
$report += ""
$report += "by group:"
$report += $byGroup
$report += ""
$report += "---- missing english (up to 40) ----"
foreach ($e in ($missingEn | Select-Object -First 40)) {
    $report += "[$($e.group)] RU=$($e.ru) | ID=$($e.id) | $($e.source)"
}
$report += ""
$report += "---- missing russian (up to 40) ----"
foreach ($e in ($missingRu | Select-Object -First 40)) {
    $report += "[$($e.group)] EN=$($e.en) | ID=$($e.id) | $($e.source)"
}
$report += ""
$report += "---- missing indonesian (up to 60) ----"
foreach ($e in ($missingId | Select-Object -First 60)) {
    $report += "[$($e.group)] RU=$($e.ru) | EN=$($e.en) | $($e.source)"
}
$report += ""
$report += "---- english has cyrillic (up to 30) ----"
foreach ($e in ($enCyr | Select-Object -First 30)) {
    $report += "[$($e.group)] EN=$($e.en) | RU=$($e.ru)"
}
$report += ""
$report += "---- indonesian equals english (up to 30) ----"
foreach ($e in ($sameEnId | Select-Object -First 30)) {
    $report += "[$($e.group)] $($e.en)"
}

[System.IO.File]::WriteAllLines("$outDir\audit.txt", $report, [Text.UTF8Encoding]::new($false))

$json = $entries | ConvertTo-Json -Depth 5
[System.IO.File]::WriteAllText("$outDir\catalog.json", $json, [Text.UTF8Encoding]::new($false))
Write-Output ($report[0..12] -join "`n")

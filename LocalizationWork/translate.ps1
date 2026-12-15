$ErrorActionPreference = "Stop"
$root = "P:\Unity\Special"
$catalogPath = "$root\LocalizationWork\catalog.json"
$outDir = "$root\Assets\Resources\Localization"
$cachePath = "$root\LocalizationWork\mt-cache.tsv"
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

function Get-LocKey([string]$ru, [string]$en) {
    if ($null -eq $ru) { $ru = "" }
    if ($null -eq $en) { $en = "" }
    $raw = $en.Trim() + [char]0x1F + $ru.Trim()
    $sha = [Security.Cryptography.SHA1]::Create()
    $bytes = $sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($raw))
    $sha.Dispose()
    -join ($bytes[0..7] | ForEach-Object { $_.ToString("x2") })
}

function Unescape-Cs([string]$s) {
    $sb = New-Object System.Text.StringBuilder
    for ($i = 0; $i -lt $s.Length; $i++) {
        $c = $s[$i]
        if ($c -ne '\') { [void]$sb.Append($c); continue }
        if ($i + 1 -ge $s.Length) { break }
        $n = $s[$i + 1]
        switch ($n) {
            'n' { [void]$sb.Append("`n"); $i++; continue }
            'r' { [void]$sb.Append("`r"); $i++; continue }
            't' { [void]$sb.Append("`t"); $i++; continue }
            '\' { [void]$sb.Append('\'); $i++; continue }
            '"' { [void]$sb.Append('"'); $i++; continue }
            'u' {
                if ($i + 5 -lt $s.Length) {
                    $hex = $s.Substring($i + 2, 4)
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

function Get-CodeTriples {
    $list = New-Object System.Collections.Generic.List[object]
    $files = Get-ChildItem "$root\Assets\Scripts" -Filter *.cs
    foreach ($file in $files) {
        $text = [IO.File]::ReadAllText($file.FullName)
        $idx = 0
        while ($true) {
            $a = $text.IndexOf("Localization.T(", $idx)
            $b = $text.IndexOf("Localization.Format(", $idx)
            if ($a -lt 0 -and $b -lt 0) { break }
            $start = $a
            $mark = "Localization.T("
            if ($b -ge 0 -and ($a -lt 0 -or $b -lt $a)) { $start = $b; $mark = "Localization.Format(" }
            $i = $start + $mark.Length
            $depth = 1
            $args = New-Object System.Text.StringBuilder
            while ($i -lt $text.Length -and $depth -gt 0) {
                $ch = $text[$i]
                if ($ch -eq '(') { $depth++ }
                elseif ($ch -eq ')') { $depth--; if ($depth -eq 0) { break } }
                [void]$args.Append($ch)
                $i++
            }
            $idx = $i + 1
            $body = $args.ToString()
            $strings = New-Object System.Collections.Generic.List[string]
            $q = 0
            while ($q -lt $body.Length) {
                $hit = $body.IndexOf('"', $q)
                if ($hit -lt 0) { break }
                $sb = New-Object System.Text.StringBuilder
                $p = $hit + 1
                while ($p -lt $body.Length) {
                    $c = $body[$p]
                    if ($c -eq '\') {
                        if ($p + 1 -lt $body.Length) { [void]$sb.Append($c); [void]$sb.Append($body[$p + 1]); $p += 2; continue }
                    }
                    if ($c -eq '"') { break }
                    [void]$sb.Append($c)
                    $p++
                }
                $strings.Add((Unescape-Cs $sb.ToString()))
                $q = $p + 1
                if ($strings.Count -ge 3) { break }
            }
            if ($strings.Count -ge 3) {
                $list.Add([pscustomobject]@{ ru = $strings[0]; en = $strings[1]; id = $strings[2]; group = "code" })
            }
        }
    }
    return $list
}

function Escape-Json([string]$s) {
    if ($null -eq $s) { return "" }
    $sb = New-Object System.Text.StringBuilder
    foreach ($ch in $s.ToCharArray()) {
        $code = [int]$ch
        switch ($code) {
            34 { [void]$sb.Append('\"'); continue }
            92 { [void]$sb.Append('\\'); continue }
            10 { [void]$sb.Append('\n'); continue }
            13 { [void]$sb.Append('\r'); continue }
            9 { [void]$sb.Append('\t'); continue }
            default {
                if ($code -lt 32) { [void]$sb.Append('\u{0:x4}' -f $code) }
                else { [void]$sb.Append($ch) }
            }
        }
    }
    return $sb.ToString()
}

function Protect-Tokens([string]$s) {
    $map = New-Object System.Collections.Generic.List[string]
    $out = [regex]::Replace($s, '\{(\d+)\}', {
        param($m)
        $script:protectMap.Add($m.Value) | Out-Null
        '[[[' + ($script:protectMap.Count - 1) + ']]]'
    })
    return $out
}

function Restore-Tokens([string]$s) {
    if ($null -eq $s) { return $s }
    return [regex]::Replace($s, '\[\[\[(\d+)\]\]\]', {
        param($m)
        $n = [int]$m.Groups[1].Value
        if ($n -ge 0 -and $n -lt $script:protectMap.Count) { return $script:protectMap[$n] }
        return $m.Value
    })
}

$mtHeaders = @{ "User-Agent" = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36" }

function Invoke-Mt([string]$text, [string]$sl, [string]$tl) {
    $q = [uri]::EscapeDataString($text)
    $url = "https://clients5.google.com/translate_a/single?client=dict-chrome-ex&sl=$sl&tl=$tl&dt=t&q=$q"
    for ($try = 0; $try -lt 6; $try++) {
        try {
            $resp = Invoke-WebRequest -Uri $url -Headers $mtHeaders -UseBasicParsing -TimeoutSec 40
            $data = $resp.Content | ConvertFrom-Json
            $parts = New-Object System.Collections.Generic.List[string]
            foreach ($chunk in $data[0]) { $parts.Add([string]$chunk[0]) }
            return ($parts -join "")
        }
        catch {
            Start-Sleep -Seconds ([Math]::Min(20, 2 + $try * 3))
        }
    }
    return $null
}

$targets = @(
    @{ name = "French"; code = "fr"; gap = $false },
    @{ name = "German"; code = "de"; gap = $false },
    @{ name = "SpanishSpain"; code = "es"; gap = $false },
    @{ name = "Japanese"; code = "ja"; gap = $false },
    @{ name = "Korean"; code = "ko"; gap = $false },
    @{ name = "Polish"; code = "pl"; gap = $false },
    @{ name = "PortugueseBrazil"; code = "pt"; gap = $false },
    @{ name = "PortuguesePortugal"; code = "pt-PT"; gap = $false },
    @{ name = "ChineseSimplified"; code = "zh-CN"; gap = $false },
    @{ name = "SpanishLatinAmerica"; code = "es-419"; gap = $false },
    @{ name = "ChineseTraditional"; code = "zh-TW"; gap = $false },
    @{ name = "Turkish"; code = "tr"; gap = $false },
    @{ name = "Ukrainian"; code = "uk"; gap = $false },
    @{ name = "Vietnamese"; code = "vi"; gap = $false },
    @{ name = "English"; code = "en"; gap = $true },
    @{ name = "Russian"; code = "ru"; gap = $true },
    @{ name = "Indonesian"; code = "id"; gap = $true }
)

Add-Type -AssemblyName System.Web.Extensions
function Read-JsonFile([string]$path) {
    $serializer = New-Object System.Web.Script.Serialization.JavaScriptSerializer
    $serializer.MaxJsonLength = [int]::MaxValue
    $serializer.RecursionLimit = 8
    $text = [IO.File]::ReadAllText($path, [Text.UTF8Encoding]::new($false))
    return @($serializer.DeserializeObject($text))
}

Write-Output "loading catalog"
$entries = @(Read-JsonFile $catalogPath)
$listsPath = "$root\LocalizationWork\lists.json"
if (Test-Path $listsPath) {
    $entries += @(Read-JsonFile $listsPath)
}
$entries += @(Get-CodeTriples)
Write-Output "entries $($entries.Count) code and lists included"

$cache = @{}
if (Test-Path $cachePath) {
    foreach ($line in [IO.File]::ReadAllLines($cachePath, [Text.UTF8Encoding]::new($false))) {
        $bits = $line -split "`t", 4
        if ($bits.Count -ne 4) { continue }
        try {
            $src = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($bits[2]))
            $dst = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($bits[3]))
            $cache[$bits[0] + "`t" + $bits[1] + "`t" + $src] = $dst
        }
        catch { }
    }
}
$cacheWriter = New-Object IO.StreamWriter($cachePath, $true, [Text.UTF8Encoding]::new($false))

function Remember([string]$sl, [string]$tl, [string]$source, [string]$translated) {
    $cache["$sl`t$tl`t$source"] = $translated
    $b64s = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($source))
    $b64d = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($translated))
    $cacheWriter.WriteLine("$sl`t$tl`t$b64s`t$b64d")
}

function Translate-One([string]$item, [string]$sl, [string]$tl) {
    $script:protectMap = New-Object System.Collections.Generic.List[string]
    $one = Invoke-Mt (Protect-Tokens $item) $sl $tl
    if ($null -eq $one) { $one = $item }
    Remember $sl $tl $item (Restore-Tokens $one)
}

function Translate-Many([string[]]$lines, [string]$sl, [string]$tl) {
    $pending = New-Object System.Collections.Generic.List[string]
    foreach ($line in $lines) {
        if (-not $cache.ContainsKey("$sl`t$tl`t$line")) { $pending.Add($line) }
    }
    $script:mtBatch = New-Object System.Collections.Generic.List[string]
    $script:mtChars = 0
    $done = 0
    function Flush-Batch([string]$srcLang, [string]$dstLang) {
        if ($script:mtBatch.Count -eq 0) { return }
        $script:protectMap = New-Object System.Collections.Generic.List[string]
        $protected = @()
        foreach ($item in $script:mtBatch) { $protected += (Protect-Tokens $item) }
        $joined = $protected -join "`n"
        $translated = Invoke-Mt $joined $srcLang $dstLang
        $split = @()
        if ($null -ne $translated) { $split = @($translated -split "`n", -1) }
        if ($split.Count -ne $script:mtBatch.Count) {
            foreach ($item in @($script:mtBatch)) { Translate-One $item $srcLang $dstLang }
        }
        else {
            for ($n = 0; $n -lt $script:mtBatch.Count; $n++) {
                Remember $srcLang $dstLang $script:mtBatch[$n] (Restore-Tokens $split[$n])
            }
        }
        $cacheWriter.Flush()
        $script:done += $script:mtBatch.Count
        if (($script:done % 80) -lt 8) { Write-Output "  $dstLang $script:done / pending-start" }
        $script:mtBatch.Clear()
        $script:mtChars = 0
    }
    $script:done = 0
    foreach ($item in $pending) {
        if ($item.Contains("`n") -or $item.Contains("`r")) {
            Flush-Batch $sl $tl
            Translate-One $item $sl $tl
            $script:done++
            continue
        }
        if ($script:mtBatch.Count -ge 10 -or ($script:mtChars + $item.Length) -gt 1200) { Flush-Batch $sl $tl }
        $script:mtBatch.Add($item)
        $script:mtChars += $item.Length + 1
    }
    Flush-Batch $sl $tl
    Write-Output "  $tl translated $($pending.Count)"
}

foreach ($target in $targets) {
    $name = $target.name
    $code = $target.code
    $needed = New-Object System.Collections.Generic.List[object]
    $sources = New-Object 'System.Collections.Generic.HashSet[string]'
    foreach ($e in $entries) {
        $ru = if ($null -eq $e.ru) { "" } else { ([string]$e.ru).Trim() }
        $en = if ($null -eq $e.en) { "" } else { ([string]$e.en).Trim() }
        $id = if ($null -eq $e.id) { "" } else { ([string]$e.id).Trim() }
        if ($ru -eq "" -and $en -eq "") { continue }
        $sl = $null
        $src = $null
        $take = $false
        if ($target.gap) {
            if ($name -eq "English" -and $en -eq "" -and $ru -ne "") { $take = $true; $sl = "ru"; $src = $ru }
            elseif ($name -eq "Russian" -and $ru -eq "" -and $en -ne "") { $take = $true; $sl = "en"; $src = $en }
            elseif ($name -eq "Indonesian" -and $id -eq "") {
                $take = $true
                if ($en -ne "") { $sl = "en"; $src = $en } else { $sl = "ru"; $src = $ru }
            }
        }
        else {
            $take = $true
            if ($name -eq "Ukrainian" -and $ru -ne "") { $sl = "ru"; $src = $ru }
            elseif ($en -ne "") { $sl = "en"; $src = $en }
            else { $sl = "ru"; $src = $ru }
        }
        if (-not $take -or [string]::IsNullOrWhiteSpace($src)) { continue }
        $needed.Add([pscustomobject]@{ key = (Get-LocKey $ru $en); sl = $sl; src = $src })
        [void]$sources.Add($sl + [char]0x1E + $src)
    }
    $bySl = @{}
    foreach ($pair in $sources) {
        $tab = $pair.IndexOf([char]0x1E)
        $sl = $pair.Substring(0, $tab)
        $src = $pair.Substring($tab + 1)
        if (-not $bySl.ContainsKey($sl)) { $bySl[$sl] = New-Object System.Collections.Generic.List[string] }
        $bySl[$sl].Add($src)
    }
    foreach ($sl in @($bySl.Keys)) {
        Write-Output "$name from $sl count $($bySl[$sl].Count)"
        Translate-Many $bySl[$sl].ToArray() $sl $code
    }
    $table = @{}
    foreach ($item in $needed) {
        $ck = $item.sl + "`t" + $code + "`t" + $item.src
        if ($cache.ContainsKey($ck) -and -not [string]::IsNullOrWhiteSpace($cache[$ck])) {
            $table[$item.key] = $cache[$ck]
        }
    }
    $sb = New-Object System.Text.StringBuilder
    [void]$sb.Append('{"entries":[')
    $first = $true
    foreach ($k in $table.Keys) {
        if (-not $first) { [void]$sb.Append(',') }
        $first = $false
        [void]$sb.Append('{"k":"')
        [void]$sb.Append((Escape-Json $k))
        [void]$sb.Append('","v":"')
        [void]$sb.Append((Escape-Json $table[$k]))
        [void]$sb.Append('"}')
    }
    [void]$sb.Append(']}')
    $path = Join-Path $outDir ($name + ".json")
    [IO.File]::WriteAllText($path, $sb.ToString(), [Text.UTF8Encoding]::new($false))
    Write-Output "wrote $name $($table.Count)"
}

$cacheWriter.Close()
Write-Output "done"

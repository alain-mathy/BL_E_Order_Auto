Get-ChildItem -Recurse -Include *.cs, *.razor, *.json | 
Where-Object { $_.FullName -notmatch "\\bin\\|\\obj\\|\\Properties\\|appsettings" } | 
ForEach-Object { 
    "--- FICHIER: $($_.FullName) ---"
    Get-Content $_.FullName
    "`n"
} | Out-File -FilePath "mon_projet.txt" -Encoding utf8

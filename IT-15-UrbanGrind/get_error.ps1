$build = dotnet build --nologo /v:m /p:GenerateFullPaths=true
$err = $build | Select-String -Pattern 'error CS'
$err | Out-File -FilePath "full_error.txt" -Encoding utf8

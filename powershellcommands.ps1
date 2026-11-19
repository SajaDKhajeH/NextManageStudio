#get all files of current directory:
Get-ChildItem -Recurse -File | Where-Object { $_.FullName -notmatch '\\(bin|obj|node_modules|\.git|\.vs|packages)\\' } | ForEach-Object { $_.FullName.Replace($PWD.Path + '\', '') }


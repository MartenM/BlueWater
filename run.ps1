# Starts the backend API and frontend preview, each in its own terminal.
$root = $PSScriptRoot

if (Get-Command wt.exe -ErrorAction SilentlyContinue) {
	wt.exe -w 0 new-tab --title "Backend API" -d "$root\backend" powershell -NoExit -Command "dotnet run --project src/Bluewater.Api" `; `
		new-tab --title "Frontend Preview" -d "$root\frontend" powershell -NoExit -Command "pnpm run preview"
} else {
	Start-Process powershell -ArgumentList "-NoExit", "-Command", "dotnet run --project src/Bluewater.Api" -WorkingDirectory "$root\backend"
	Start-Process powershell -ArgumentList "-NoExit", "-Command", "pnpm run preview" -WorkingDirectory "$root\frontend"
}

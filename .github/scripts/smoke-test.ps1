param(
    [Parameter(Mandatory = $true)]
    [string] $Executable
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes

$process = Start-Process -FilePath $Executable -PassThru
try {
    $deadline = (Get-Date).AddSeconds(30)
    while (-not $process.HasExited -and $process.MainWindowHandle -eq 0 -and (Get-Date) -lt $deadline) {
        Start-Sleep -Milliseconds 500
        $process.Refresh()
    }
    if ($process.HasExited) {
        throw "El programa se cerró al abrirlo (código $($process.ExitCode))."
    }
    if ($process.MainWindowHandle -eq 0) {
        throw 'El programa no mostró su ventana en 30 segundos.'
    }

    Start-Sleep -Seconds 2
    $window = [System.Windows.Automation.AutomationElement]::FromHandle($process.MainWindowHandle)
    $texts = @($window.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition) |
        ForEach-Object { $_.Current.Name } |
        Where-Object { $_ })

    Write-Host "Ventana: $($window.Current.Name)"
    $texts | ForEach-Object { Write-Host "  $_" }

    if ($texts | Where-Object { $_ -like 'Falta el programa FFmpeg*' }) {
        throw 'El programa no encontró ffmpeg.exe y ffprobe.exe en su carpeta.'
    }
    if ($texts | Where-Object { $_ -like 'Ocurri* un error inesperado*' }) {
        throw 'El programa mostró un error inesperado al abrir.'
    }
    if (-not ($texts | Where-Object { $_ -like 'Extrae im*genes de un video*' })) {
        throw 'No apareció la pantalla principal del programa.'
    }
}
finally {
    if (-not $process.HasExited) {
        $process.Kill()
    }
}

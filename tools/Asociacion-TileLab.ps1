param([Parameter(Mandatory)][ValidateSet('Registrar','Retirar')] [string]$Accion,[string]$Ejecutable)
$ErrorActionPreference='Stop'
$classes='HKCU:\Software\Classes'
$id='FargaStudios.TileLab.Project.Dev'
$prog=Join-Path $classes $id
$list=Join-Path $classes '.tlproj\OpenWithProgids'
if($Accion -eq 'Registrar'){
    $exe=(Resolve-Path -LiteralPath $Ejecutable).Path
    if([IO.Path]::GetFileName($exe) -ne 'TileLab.App.exe'){throw 'Selecciona TileLab.App.exe'}
    if(Test-Path $prog){throw 'La asociación de desarrollo ya existe.'}
    New-Item $prog | Out-Null
    Set-Item $prog -Value 'TileLab Project'
    New-Item "$prog\DefaultIcon" -Force | Out-Null
    Set-Item "$prog\DefaultIcon" -Value ('"{0}",0' -f $exe)
    New-Item "$prog\shell\open\command" -Force | Out-Null
    Set-Item "$prog\shell\open\command" -Value ('"{0}" "%1"' -f $exe)
    New-Item $list -Force | Out-Null
    New-ItemProperty $list -Name $id -PropertyType String -Value '' -Force | Out-Null
}else{
    if(Test-Path $list){Remove-ItemProperty $list -Name $id -ErrorAction SilentlyContinue}
    if(Test-Path $prog){Remove-Item -LiteralPath $prog -Recurse}
}

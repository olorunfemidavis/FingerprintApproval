# Shows the approval window for a pretend command. Nothing is deleted, whatever you choose.
$json = '{"toolCall":{"name":"run_command","args":{"CommandLine":"Remove-Item C:\\work\\old-files -Recurse -Force"}},"cwd":"C:\\work\\my project"}'
$json | & "$PSScriptRoot\bin\FingerprintApproval.exe"

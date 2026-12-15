set -eu
D=$(echo sdk/shared/Microsoft.NETCore.App/8.0.*)
for t in test test-chat; do
 sdk/dotnet sdk/tasks/netcore/bincore/csc.dll -nologo -out:$t.dll $(for f in "$D"/*.dll; do echo -r:$f; done) $t.cs Lumi/Quota.cs Lumi/Chat.cs
 echo '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' > "$t.runtimeconfig.json"
 PATH="$PWD/mock:$PATH" sdk/dotnet "$t.dll"
done

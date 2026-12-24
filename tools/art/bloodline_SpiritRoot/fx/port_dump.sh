cd /home/claude/cc; R=/usr/lib/dotnet/packs/Microsoft.NETCore.App.Ref/8.0.34/ref/net8.0
dotnet /usr/lib/dotnet/sdk/*/Roslyn/bincore/csc.dll -nologo -langversion:9 -nostdlib -noconfig -nowarn:CS1701,CS1702 -out:port/dump.dll $(ls $R/*.dll|sed 's/^/-r:/') -r:libs/unity/UnityEngine.CoreModule.dll -r:out/DipanVfx.Runtime.dll port/Dump.cs | grep -E error
cp libs/unity/UnityEngine.CoreModule.dll libs/unity/UnityEngine.SharedInternalsModule.dll out/DipanVfx.Runtime.dll port/
echo '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' > port/dump.runtimeconfig.json
dotnet port/dump.dll "$@"

cd /home/claude/swgame/run; REF=$(ls -d /usr/lib/dotnet/packs/Microsoft.NETCore.App.Ref/*/ref/net8.0)
dotnet /usr/lib/dotnet/sdk/8.0.134/Roslyn/bincore/csc.dll -nologo -noconfig -nostdlib+ -optimize+ -unsafe -langversion:11 -out:Dump.dll $(for f in $REF/*.dll; do echo -r:$f; done) -r:/home/claude/cmp/man/UnityEngine/UnityEngine.CoreModule.dll -r:/home/claude/cmp/o/Player.dll Dump.cs | grep -v warning
cp /home/claude/cmp/o/Player.dll /home/claude/cmp/man/UnityEngine/UnityEngine.CoreModule.dll /home/claude/cmp/man/UnityEngine/UnityEngine.SharedInternalsModule.dll .
cp /home/claude/cmp/man/UnityEngine/UnityEngine.dll . 2>/dev/null
echo '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' > Dump.runtimeconfig.json

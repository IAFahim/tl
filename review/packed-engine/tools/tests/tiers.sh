cd /home/user/rv/tests-new
F="FullyQualifiedName~PackStress|FullyQualifiedName~DenseOracle|FullyQualifiedName~PureControl|FullyQualifiedName~KindShapePure|FullyQualifiedName~KindUnityHash|FullyQualifiedName~KindSampleHash|FullyQualifiedName~HostParity"
echo "AVX2=0 $(DOTNET_EnableAVX2=0 taskset -c 3 dotnet test tests/Tl.Systems.Tests/Tl.Systems.Tests.csproj -c Release --no-build --filter "$F" 2>&1 | grep -E 'Failed|Passed!')"
echo "scalar $(DOTNET_EnableHWIntrinsic=0 taskset -c 3 dotnet test tests/Tl.Systems.Tests/Tl.Systems.Tests.csproj -c Release --no-build --filter "$F" 2>&1 | grep -E 'Failed|Passed!')"
echo "avx512=0 $(DOTNET_EnableAVX512=0 DOTNET_EnableAVX512F=0 taskset -c 3 dotnet test tests/Tl.Systems.Tests/Tl.Systems.Tests.csproj -c Release --no-build --filter "$F" 2>&1 | grep -E 'Failed|Passed!')"

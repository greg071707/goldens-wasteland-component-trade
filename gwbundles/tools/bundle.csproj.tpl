<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net48</TargetFramework>
    <PlatformTarget>x64</PlatformTarget>
    <AssemblyName>@NAME@</AssemblyName>
    <RootNamespace>@NAME@</RootNamespace>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <Version>1.0.0</Version>
    <LangVersion>10.0</LangVersion>
@PROPS@
    <AppendTargetFrameworkToOutputPath>false</AppendTargetFrameworkToOutputPath>
    <GenerateDocumentationFile>false</GenerateDocumentationFile>
    <TorchDir Condition="'$(TorchDir)' == ''">$(MSBuildThisFileDirectory)..\..\deps\torch</TorchDir>
    <SEBin Condition="'$(SEBin)' == ''">$(MSBuildThisFileDirectory)..\..\deps\DedicatedServer64</SEBin>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.NETFramework.ReferenceAssemblies" Version="1.0.3" PrivateAssets="all" />
@PACKAGES@
  </ItemGroup>

  <ItemGroup>
    <Reference Include="$(TorchDir)\Torch.dll" Private="false" />
    <Reference Include="$(TorchDir)\Torch.API.dll" Private="false" />
    <Reference Include="$(TorchDir)\NLog.dll" Private="false" />
    <Reference Include="$(TorchDir)\Torch.Server.exe" Private="false" Condition="Exists('$(TorchDir)\Torch.Server.exe')" />
    <Reference Include="$(TorchDir)\Newtonsoft.Json.dll" Private="false" />
    <Reference Include="$(SEBin)\Sandbox.*.dll" Private="false" />
    <Reference Include="$(SEBin)\SpaceEngineers.*.dll" Private="false" />
    <Reference Include="$(SEBin)\VRage*.dll" Private="false" />
    <Reference Include="$(SEBin)\HavokWrapper.dll" Private="false" Condition="Exists('$(SEBin)\HavokWrapper.dll')" />
    <Reference Include="$(SEBin)\ProtoBuf.Net*.dll" Private="false" />
    <Reference Include="$(SEBin)\protobuf-net*.dll" Private="false" />
    <Reference Include="System.Net.Http" />
    <Reference Include="PresentationCore" />
    <Reference Include="PresentationFramework" />
    <Reference Include="WindowsBase" />
    <Reference Include="System.Xaml" />
  </ItemGroup>

  <ItemGroup>
    <Compile Include="..\core\*.cs" />
    <Compile Include="Bundle.cs" />
@MODULES@
@RESOURCES@
  </ItemGroup>

  <ItemGroup>
    <None Include="manifest.xml" CopyToOutputDirectory="PreserveNewest" />
  </ItemGroup>

</Project>

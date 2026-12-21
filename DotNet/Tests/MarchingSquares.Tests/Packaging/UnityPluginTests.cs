using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using NUnit.Framework;
using Reromanlee.MarchingSquares.Extraction;

namespace Reromanlee.MarchingSquares.Tests.Packaging
{
    [TestFixture]
    internal sealed class UnityPluginTests
    {
        private const string FingerprintKey = "SourceFingerprint";
        private const string PluginFileName = "Reromanlee.MarchingSquares.dll";
        private const string DocumentationFileName = "Reromanlee.MarchingSquares.xml";
        private const string RepositoryPrefix = "/MarchingSquares/";
        private const string UpdateCommand = "dotnet build DotNet/MarchingSquares.sln --configuration Release";
        private static readonly Guid SourceLinkKind = new Guid("CC110556-A091-4D38-9FEC-25AB9A351A6A");

        [Test]
        public void UnityPackageHoldsCurrentLibraryAndDocumentation()
        {
            string pluginsFolder = Path.Combine(FindRepositoryRoot(), "UnityPackage", "Runtime", "Plugins");
            string pluginPath = Path.Combine(pluginsFolder, PluginFileName);
            string docsPath = Path.Combine(pluginsFolder, DocumentationFileName);

            Assert.IsTrue(File.Exists(pluginPath), $"Missing plugin DLL. Build with: {UpdateCommand}");
            Assert.IsTrue(File.Exists(docsPath), $"Missing XML documentation. Build with: {UpdateCommand}");

            string? expected = typeof(MarchingSquaresMesher).Assembly
                .GetCustomAttributes<AssemblyMetadataAttribute>()
                .Single(attribute => attribute.Key == FingerprintKey).Value;
            string? packaged = ReadAssemblyAttribute(pluginPath, nameof(AssemblyMetadataAttribute), FingerprintKey);
            Assert.AreEqual(expected, packaged, $"Stale plugin DLL in UnityPackage. Rebuild with: {UpdateCommand}");
        }

        [Test]
        public void UnityPackageLibraryContainsCleanDeterministicPdb()
        {
            string pluginPath = Path.Combine(FindRepositoryRoot(), "UnityPackage", "Runtime", "Plugins", PluginFileName);
            string? version = ReadAssemblyAttribute(pluginPath, nameof(AssemblyInformationalVersionAttribute), null);
            Assert.IsNotNull(version);
            Assert.IsFalse(version!.Contains('+'), $"Informational version leaks commit hash: {version}");

            using (FileStream stream = File.OpenRead(pluginPath))
            using (PEReader peReader = new PEReader(stream))
            {
                DebugDirectoryEntry embedded = peReader.ReadDebugDirectory()
                    .Single(entry => entry.Type == DebugDirectoryEntryType.EmbeddedPortablePdb);
                using (MetadataReaderProvider provider = peReader.ReadEmbeddedPortablePdbDebugDirectoryData(embedded))
                {
                    MetadataReader pdb = provider.GetMetadataReader();
                    foreach (CustomDebugInformationHandle handle in pdb.CustomDebugInformation)
                    {
                        Assert.AreNotEqual(SourceLinkKind, pdb.GetGuid(pdb.GetCustomDebugInformation(handle).Kind));
                    }

                    foreach (DocumentHandle handle in pdb.Documents)
                    {
                        string document = pdb.GetString(pdb.GetDocument(handle).Name);
                        StringAssert.StartsWith(RepositoryPrefix, document);
                    }
                }
            }
        }

        private static string? ReadAssemblyAttribute(string assemblyPath, string attributeName, string? key)
        {
            using (FileStream stream = File.OpenRead(assemblyPath))
            using (PEReader peReader = new PEReader(stream))
            {
                MetadataReader reader = peReader.GetMetadataReader();
                foreach (CustomAttributeHandle handle in reader.GetAssemblyDefinition().GetCustomAttributes())
                {
                    CustomAttribute attribute = reader.GetCustomAttribute(handle);
                    if (attribute.Constructor.Kind != HandleKind.MemberReference)
                    {
                        continue;
                    }

                    MemberReference constructor = reader.GetMemberReference((MemberReferenceHandle)attribute.Constructor);
                    if (constructor.Parent.Kind != HandleKind.TypeReference ||
                        reader.GetString(reader.GetTypeReference((TypeReferenceHandle)constructor.Parent).Name) != attributeName)
                    {
                        continue;
                    }

                    BlobReader blob = reader.GetBlobReader(attribute.Value);
                    blob.ReadUInt16();
                    string? first = blob.ReadSerializedString();
                    if (key == null)
                    {
                        return first;
                    }

                    if (first == key)
                    {
                        return blob.ReadSerializedString();
                    }
                }
            }

            return null;
        }

        private static string FindRepositoryRoot()
        {
            DirectoryInfo? directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (directory != null && Directory.Exists(Path.Combine(directory.FullName, "UnityPackage")) == false)
            {
                directory = directory.Parent;
            }

            if (directory == null)
            {
                throw new InvalidOperationException("Tests ran outside the repository root.");
            }

            return directory.FullName;
        }
    }
}

using System;
using System.IO;
using System.Xml;
using Axinom.Cpix.Internal;
using Xunit;

namespace Axinom.Cpix.Tests
{
	public sealed class RootAttributeTests
	{
		[Fact]
		public void ContentId_ByDefault_IsNull()
		{
			var document = new CpixDocument();
			Assert.Null(document.ContentId);
		}

		[Fact]
		public void ContentId_WhenNull_IsNotSerialized()
		{
			var document = new CpixDocument();
			document.ContentId = null;

			var buffer = new MemoryStream();
			document.Save(buffer);
			buffer.Position = 0;

			var xmlDocument = new XmlDocument();
			xmlDocument.Load(buffer);

			var contentIdAttribute = xmlDocument.DocumentElement.GetAttributeNode(DocumentRootElement.ContentIdAttributeName);

			Assert.Null(contentIdAttribute);
		}

		[Theory]
		[InlineData(null)]
		[InlineData("")]
		[InlineData("hello")]
		public void ContentId_WhenSetToVariousValues_SurvivesRoundtrip(string expectedContentId)
		{
			var document = new CpixDocument();
			document.ContentId = expectedContentId;
			document = TestHelpers.Reload(document);

			Assert.NotNull(document.ContentKeys);
			Assert.Equal(expectedContentId, document.ContentId);
		}

		[Fact]
		public void ContentId_WhenSetWhileDocumentIsReadOnly_ThrowsInvalidOperationException()
		{
			var document = new CpixDocument();
			document.SignedBy = TestHelpers.Certificate1WithPrivateKey;
			document = TestHelpers.Reload(document);

			Assert.Throws<InvalidOperationException>(() => document.ContentId = "fail");
		}

		[Fact]
		public void Version_ByDefault_Is24()
		{
			var document = new CpixDocument();
			Assert.Equal("2.4", document.Version);
		}

		[Fact]
		public void Version_ByDefault_IsSerialized()
		{
			var xmlDocument = TestHelpers.SaveToXml(new CpixDocument());

			Assert.Equal("2.4", xmlDocument.DocumentElement.GetAttribute(DocumentRootElement.VersionAttributeName));
		}

		[Fact]
		public void Version_WhenNotInLoadedDocument_RemainsNullAfterRoundtrip()
		{
			const string CpixWithoutVersion = "<?xml version=\"1.0\" encoding=\"utf-8\"?><CPIX xmlns=\"urn:dashif:org:cpix\" />";

			var document = CpixDocument.Load(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(CpixWithoutVersion)));
			Assert.Null(document.Version);

			document = TestHelpers.Reload(document);
			Assert.Null(document.Version);
		}

		[Theory]
		[InlineData("2.3")]
		[InlineData("2.5")]
		public void Version_WhenLoadedDocumentDeclaresOtherVersionAndIsValid_IsLoaded(string declaredVersion)
		{
			// Documents declaring other versions are accepted as long as they pass the CPIX 2.4 schema.
			var cpix = $"<?xml version=\"1.0\" encoding=\"utf-8\"?><CPIX version=\"{declaredVersion}\" xmlns=\"urn:dashif:org:cpix\" />";

			var document = CpixDocument.Load(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(cpix)));

			Assert.Equal(declaredVersion, document.Version);
		}

		[Fact]
		public void Version_WhenNull_IsNotSerialized()
		{
			var document = new CpixDocument();
			document.Version = null;

			var buffer = new MemoryStream();
			document.Save(buffer);
			buffer.Position = 0;

			var xmlDocument = new XmlDocument();
			xmlDocument.Load(buffer);

			var versionAttribute = xmlDocument.DocumentElement.GetAttributeNode(DocumentRootElement.VersionAttributeName);

			Assert.Null(versionAttribute);
		}

		[Theory]
		[InlineData(null)]
		[InlineData("2.4")]
		[InlineData("2.3")]
		[InlineData("3.0")]
		[InlineData("20.30")]
		public void Version_WhenSetToVariousValues_SurvivesRoundtrip(string expectedVersion)
		{
			var document = new CpixDocument();
			document.Version = expectedVersion;
			document = TestHelpers.Reload(document);

			Assert.NotNull(document.ContentKeys);
			Assert.Equal(expectedVersion, document.Version);
		}

		[Fact]
		public void Version_WhenSetWhileDocumentIsReadOnly_ThrowsInvalidOperationException()
		{
			var document = new CpixDocument();
			document.SignedBy = TestHelpers.Certificate1WithPrivateKey;
			document = TestHelpers.Reload(document);

			Assert.Throws<InvalidOperationException>(() => document.Version = "2.3");
		}

		[Theory]
		[InlineData("")]
		[InlineData("abcd")]
		[InlineData("2")]
		[InlineData("2x4")]
		[InlineData("2.4.1")]
		public void Version_WhenSetToVariousInvalidValues_ThrowsInvalidCpixDataException(string invalidVersion)
		{
			var document = new CpixDocument();

			Assert.Throws<InvalidCpixDataException>(() => document.Version = invalidVersion);
		}
	}
}

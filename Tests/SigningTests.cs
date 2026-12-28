using System;
using System.Linq;
using Xunit;

namespace Axinom.Cpix.Tests
{
	public sealed class SigningTests
	{
		// CPIX 2.4 does not allow empty lists, so the collections of an empty document cannot be
		// signed (CPIX 2.3 allowed signing empty list elements). The document itself can be.

		[Fact]
		public void AddingDocumentSignature_ToEmptyNewDocument_Succeeds()
		{
			var document = new CpixDocument();
			document.SignedBy = TestHelpers.Certificate1WithPrivateKey;

			document = TestHelpers.Reload(document);

			Assert.Equal(TestHelpers.Certificate1WithPrivateKey.Thumbprint, document.SignedBy?.Thumbprint);
		}

		[Fact]
		public void AddingDocumentSignature_ToEmptyLoadedDocument_Succeeds()
		{
			var document = new CpixDocument();
			document = TestHelpers.Reload(document);

			document.SignedBy = TestHelpers.Certificate1WithPrivateKey;

			document = TestHelpers.Reload(document);

			Assert.Equal(TestHelpers.Certificate1WithPrivateKey.Thumbprint, document.SignedBy?.Thumbprint);
		}

		[Fact]
		public void ReplacingDocumentSignature_OnEmptyDocument_Succeeds()
		{
			var document = new CpixDocument();
			document.SignedBy = TestHelpers.Certificate1WithPrivateKey;

			document = TestHelpers.Reload(document);

			document.SignedBy = TestHelpers.Certificate2WithPrivateKey;

			document = TestHelpers.Reload(document);

			Assert.Equal(TestHelpers.Certificate2WithPrivateKey.Thumbprint, document.SignedBy?.Thumbprint);
		}

		[Fact]
		public void AddingSignature_ToEmptyCollection_FailsOnSave()
		{
			var document = new CpixDocument();

			foreach (var collection in document.EntityCollections)
			{
				collection.AddSignature(TestHelpers.Certificate1WithPrivateKey);

				var ex = Assert.Throws<InvalidOperationException>(() => document.Save(new System.IO.MemoryStream()));
				Assert.Contains("empty collection cannot be signed", ex.Message);

				collection.RemoveAllSignatures();
			}
		}

		[Fact]
		public void Signatures_UseCanonicalXml11()
		{
			// CPIX 2.4 requires Canonical XML 1.1 (comments omitted) for signatures.
			var document = new CpixDocument();
			TestHelpers.PopulateCollections(document);
			document.ContentKeys.AddSignature(TestHelpers.Certificate1WithPrivateKey);
			document.SignedBy = TestHelpers.Certificate2WithPrivateKey;

			var xml = TestHelpers.SaveToXml(document);
			var namespaces = TestHelpers.CreateNamespaceManager(xml);

			var signatures = xml.SelectNodes("/cpix:CPIX/ds:Signature", namespaces).Cast<System.Xml.XmlElement>().ToList();
			Assert.Equal(2, signatures.Count);

			foreach (var signature in signatures)
			{
				Assert.Equal("http://www.w3.org/2006/12/xml-c14n11",
					((System.Xml.XmlElement)signature.SelectSingleNode("ds:SignedInfo/ds:CanonicalizationMethod", namespaces)).GetAttribute("Algorithm"));

				var transforms = signature.SelectNodes("ds:SignedInfo/ds:Reference/ds:Transforms/ds:Transform", namespaces)
					.Cast<System.Xml.XmlElement>()
					.Select(t => t.GetAttribute("Algorithm"))
					.ToList();

				Assert.Equal("http://www.w3.org/2006/12/xml-c14n11", transforms.Last());
			}
		}

		[Fact]
		public void Load_WithCanonicalXml10Signatures_VerifiesSignatures()
		{
			// Documents signed by Axinom.Cpix.V23 (CPIX 2.3) use Canonical XML 1.0 and remain verifiable.
			var document = new Axinom.Cpix.V23.CpixDocument();
			document.ContentKeys.Add(new Axinom.Cpix.V23.ContentKey { Id = Guid.NewGuid(), Value = TestHelpers.GenerateKeyData().Item2 });
			document.ContentKeys.AddSignature(TestHelpers.Certificate1WithPrivateKey);
			document.SignedBy = TestHelpers.Certificate2WithPrivateKey;

			var buffer = new System.IO.MemoryStream();
			document.Save(buffer);
			buffer.Position = 0;

			var loaded = CpixDocument.Load(buffer);

			Assert.Equal(TestHelpers.Certificate2WithPrivateKey.Thumbprint, loaded.SignedBy?.Thumbprint);
			Assert.Equal(TestHelpers.Certificate1WithPrivateKey.Thumbprint, loaded.ContentKeys.SignedBy.Single().Thumbprint);
		}

		[Fact]
		public void SignCollection_WhenRootElementHasXmlAttributes_Fails()
		{
			// See XmlDsigC14N11Transform: .NET cannot produce correct Canonical XML 1.1 for an element
			// whose ancestors have xml:* attributes, so we refuse to create such signatures.
			const string Cpix = "<?xml version=\"1.0\" encoding=\"utf-8\"?><CPIX xml:lang=\"en\" version=\"2.4\" xmlns=\"urn:dashif:org:cpix\" xmlns:pskc=\"urn:ietf:params:xml:ns:keyprov:pskc\"><ContentKeyList><ContentKey kid=\"f8c80c25-690f-4736-8132-430e5c6994ce\"><Data><pskc:Secret><pskc:PlainValue>AQIDBAUGBwgJCgECAwQFBg==</pskc:PlainValue></pskc:Secret></Data></ContentKey></ContentKeyList></CPIX>";

			var document = CpixDocument.Load(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(Cpix)));
			document.ContentKeys.AddSignature(TestHelpers.Certificate1WithPrivateKey);

			Assert.Throws<NotSupportedException>(() => document.Save(new System.IO.MemoryStream()));
		}

		[Fact]
		public void AddingSignatures_ToEverythingInFullyPopulatedNewDocument_Succeeds()
		{
			var document = new CpixDocument();
			TestHelpers.PopulateCollections(document);
			document.ContentId = "test";
			document.Version = "2.3";

			document.SignedBy = TestHelpers.Certificate1WithPrivateKey;

			foreach (var collection in document.EntityCollections)
			{
				collection.AddSignature(TestHelpers.Certificate1WithPrivateKey);
				collection.AddSignature(TestHelpers.Certificate2WithPrivateKey);
			}

			document = TestHelpers.Reload(document);

			foreach (var collection in document.EntityCollections)
			{
				Assert.Equal(2, collection.SignedBy.Count());

				Assert.Contains(collection.SignedBy, c => c.Thumbprint == TestHelpers.Certificate1WithPrivateKey.Thumbprint);
				Assert.Contains(collection.SignedBy, c => c.Thumbprint == TestHelpers.Certificate2WithPrivateKey.Thumbprint);
			}

			Assert.Equal(TestHelpers.Certificate1WithPrivateKey.Thumbprint, document.SignedBy?.Thumbprint);
		}

		[Fact]
		public void AddingSignatures_ToEverythingInFullyPopulatedLoadedDocument_Succeeds()
		{
			var document = new CpixDocument();
			TestHelpers.PopulateCollections(document);
			document.ContentId = "test";
			document.Version = "2.3";

			document = TestHelpers.Reload(document);

			document.SignedBy = TestHelpers.Certificate1WithPrivateKey;

			foreach (var collection in document.EntityCollections)
			{
				collection.AddSignature(TestHelpers.Certificate1WithPrivateKey);
				collection.AddSignature(TestHelpers.Certificate2WithPrivateKey);
			}

			document = TestHelpers.Reload(document);

			foreach (var collection in document.EntityCollections)
			{
				Assert.Equal(2, collection.SignedBy.Count());

				Assert.Contains(collection.SignedBy, c => c.Thumbprint == TestHelpers.Certificate1WithPrivateKey.Thumbprint);
				Assert.Contains(collection.SignedBy, c => c.Thumbprint == TestHelpers.Certificate2WithPrivateKey.Thumbprint);
			}

			Assert.Equal(TestHelpers.Certificate1WithPrivateKey.Thumbprint, document.SignedBy?.Thumbprint);
		}

		[Fact]
		public void AddingSignature_OnEverythingInAlreadySignedFullyPopulatedDocument_Succeeds()
		{
			var document = new CpixDocument();
			TestHelpers.PopulateCollections(document);
			document.ContentId = "test";
			document.Version = "2.3";

			document.SignedBy = TestHelpers.Certificate1WithPrivateKey;

			foreach (var collection in document.EntityCollections)
				collection.AddSignature(TestHelpers.Certificate1WithPrivateKey);

			document = TestHelpers.Reload(document);

			// Mark the entire document for re-signing, making it editable.
			document.SignedBy = TestHelpers.Certificate1WithPrivateKey;

			foreach (var collection in document.EntityCollections)
				collection.AddSignature(TestHelpers.Certificate2WithPrivateKey);

			document = TestHelpers.Reload(document);

			foreach (var collection in document.EntityCollections)
			{
				Assert.Equal(2, collection.SignedBy.Count());

				Assert.Contains(collection.SignedBy, c => c.Thumbprint == TestHelpers.Certificate1WithPrivateKey.Thumbprint);
				Assert.Contains(collection.SignedBy, c => c.Thumbprint == TestHelpers.Certificate2WithPrivateKey.Thumbprint);
			}
		}

		[Fact]
		public void ReplacingSignature_OnEverythingInFullyPopulatedDocument_Succeeds()
		{
			var document = new CpixDocument();
			TestHelpers.PopulateCollections(document);
			document.ContentId = "test";
			document.Version = "2.3";

			document.SignedBy = TestHelpers.Certificate1WithPrivateKey;

			foreach (var collection in document.EntityCollections)
				collection.AddSignature(TestHelpers.Certificate1WithPrivateKey);

			document = TestHelpers.Reload(document);

			document.SignedBy = TestHelpers.Certificate2WithPrivateKey;

			foreach (var collection in document.EntityCollections)
			{
				collection.RemoveAllSignatures();
				collection.AddSignature(TestHelpers.Certificate2WithPrivateKey);
			}

			document = TestHelpers.Reload(document);

			foreach (var collection in document.EntityCollections)
			{
				Assert.Single(collection.SignedBy);
				Assert.Equal(TestHelpers.Certificate2WithPrivateKey.Thumbprint, collection.SignedBy.Single().Thumbprint);
			}

			Assert.Equal(TestHelpers.Certificate2WithPrivateKey.Thumbprint, document.SignedBy?.Thumbprint);
		}

		[Fact]
		public void RemovingDocumentSignature_Succeeds()
		{
			var document = new CpixDocument();
			document.SignedBy = TestHelpers.Certificate1WithPrivateKey;

			document = TestHelpers.Reload(document);

			Assert.NotNull(document.SignedBy);
			document.SignedBy = null;

			document = TestHelpers.Reload(document);

			Assert.Null(document.SignedBy);
		}

		[Fact]
		public void AddSignature_WithoutPrivateKey_Fails()
		{
			var document = new CpixDocument();
			document.ContentKeys.Add(TestHelpers.GenerateContentKey());
			document.ContentKeyPeriods.Add(new ContentKeyPeriod { Id = "period_1", Index = 1});
			TestHelpers.AddUsageRule(document);

			Assert.ThrowsAny<ArgumentException>(() => document.ContentKeys.AddSignature(TestHelpers.Certificate1WithPublicKey));
			Assert.ThrowsAny<ArgumentException>(() => document.SignedBy = TestHelpers.Certificate1WithPublicKey);
			Assert.ThrowsAny<ArgumentException>(() => document.UsageRules.AddSignature(TestHelpers.Certificate1WithPublicKey));
		}
		
		[Fact]
		public void AddUsageRuleSignature_WithSignedDocument_Fails()
		{
			var document = new CpixDocument();
			document.ContentKeys.Add(TestHelpers.GenerateContentKey());
			document.ContentKeyPeriods.Add(new ContentKeyPeriod { Id = "period_1", Index = 1 });
			TestHelpers.AddUsageRule(document);
			document.SignedBy = TestHelpers.Certificate1WithPrivateKey;

			document = TestHelpers.Reload(document);

			Assert.Throws<InvalidOperationException>(() => TestHelpers.AddUsageRule(document));
		}
	}
}

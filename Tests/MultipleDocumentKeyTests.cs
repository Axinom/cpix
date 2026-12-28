using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Xml;
using Xunit;

namespace Axinom.Cpix.Tests
{
	/// <summary>
	/// CPIX 2.4 allows several document keys, each encrypting some of the content keys (DocumentKey@encryptsKey).
	/// This library reads such documents but writes only documents with a single document key.
	/// </summary>
	public sealed class MultipleDocumentKeyTests
	{
		private static readonly Guid KeyId1 = new Guid("11111111-1111-4111-8111-111111111111");
		private static readonly Guid KeyId2 = new Guid("22222222-2222-4222-8222-222222222222");

		private static readonly byte[] KeyValue1 = Enumerable.Range(1, 16).Select(i => (byte)i).ToArray();
		private static readonly byte[] KeyValue2 = Enumerable.Range(101, 16).Select(i => (byte)i).ToArray();

		/// <summary>
		/// Recipient 3 gets both document keys, recipient 4 gets only the one for content key 2.
		/// </summary>
		private static byte[] CreateDocumentWithTwoDocumentKeys()
		{
			var builder = new MultipleDocumentKeyDocumentBuilder();
			var documentKey1 = builder.AddDocumentKey(KeyId1);
			var documentKey2 = builder.AddDocumentKey(KeyId2);

			builder.AddRecipient(TestHelpers.Certificate3WithPublicKey, documentKey1, documentKey2);
			builder.AddRecipient(TestHelpers.Certificate4WithPublicKey, documentKey2);

			builder.AddContentKey(KeyId1, KeyValue1, documentKey1);
			builder.AddContentKey(KeyId2, KeyValue2, documentKey2);

			return builder.Build();
		}

		[Fact]
		public void Load_WithAllDocumentKeys_DecryptsAllContentKeys()
		{
			var document = CpixDocument.Load(new MemoryStream(CreateDocumentWithTwoDocumentKeys()), TestHelpers.Certificate3WithPrivateKey);

			Assert.True(document.ContentKeysAreReadable);
			Assert.Equal(2, document.Recipients.Count);
			Assert.Equal(KeyValue1, document.ContentKeys.Single(k => k.Id == KeyId1).Value);
			Assert.Equal(KeyValue2, document.ContentKeys.Single(k => k.Id == KeyId2).Value);
		}

		[Fact]
		public void Load_WithSomeDocumentKeys_DecryptsOnlyTheirContentKeys()
		{
			var document = CpixDocument.Load(new MemoryStream(CreateDocumentWithTwoDocumentKeys()), TestHelpers.Certificate4WithPrivateKey);

			Assert.False(document.ContentKeysAreReadable);
			Assert.Null(document.ContentKeys.Single(k => k.Id == KeyId1).Value);
			Assert.Equal(KeyValue2, document.ContentKeys.Single(k => k.Id == KeyId2).Value);
		}

		[Fact]
		public void Load_WithoutDecryptionCertificate_DecryptsNothing()
		{
			var document = CpixDocument.Load(new MemoryStream(CreateDocumentWithTwoDocumentKeys()));

			Assert.False(document.ContentKeysAreReadable);
			Assert.Equal(2, document.Recipients.Count);
			Assert.All(document.ContentKeys, k => Assert.Null(k.Value));
		}

		[Fact]
		public void Load_ThenSaveWithoutChanges_PreservesDocumentKeys()
		{
			var document = CpixDocument.Load(new MemoryStream(CreateDocumentWithTwoDocumentKeys()), TestHelpers.Certificate4WithPrivateKey);

			document = TestHelpers.Reload(document, new[] { TestHelpers.Certificate3WithPrivateKey });

			Assert.True(document.ContentKeysAreReadable);
			Assert.Equal(KeyValue1, document.ContentKeys.Single(k => k.Id == KeyId1).Value);
			Assert.Equal(KeyValue2, document.ContentKeys.Single(k => k.Id == KeyId2).Value);
		}

		[Fact]
		public void AddContentKey_ToDocumentWithMultipleDocumentKeys_Fails()
		{
			var document = CpixDocument.Load(new MemoryStream(CreateDocumentWithTwoDocumentKeys()), TestHelpers.Certificate3WithPrivateKey);

			Assert.Throws<InvalidOperationException>(() => document.ContentKeys.Add(TestHelpers.GenerateContentKey()));
		}

		[Fact]
		public void AddRecipient_ToDocumentWithMultipleDocumentKeys_Fails()
		{
			var document = CpixDocument.Load(new MemoryStream(CreateDocumentWithTwoDocumentKeys()), TestHelpers.Certificate3WithPrivateKey);

			Assert.Throws<InvalidOperationException>(() => document.Recipients.Add(new Recipient(TestHelpers.Certificate1WithPublicKey)));
		}

		[Fact]
		public void Load_WithSeveralDocumentKeysWithoutEncryptsKey_Fails()
		{
			// With several document keys in one delivery data element, each must say which content key it encrypts.
			var builder = new MultipleDocumentKeyDocumentBuilder();
			var documentKey1 = builder.AddDocumentKey(encryptsKey: null);
			var documentKey2 = builder.AddDocumentKey(KeyId2);

			builder.AddRecipient(TestHelpers.Certificate3WithPublicKey, documentKey1, documentKey2);
			builder.AddContentKey(KeyId1, KeyValue1, documentKey1);
			builder.AddContentKey(KeyId2, KeyValue2, documentKey2);

			var ex = Assert.Throws<InvalidCpixDataException>(() => CpixDocument.Load(new MemoryStream(builder.Build()), TestHelpers.Certificate3WithPrivateKey));
			Assert.Contains("encryptsKey", ex.Message);
		}

		[Fact]
		public void Load_WithSingleDocumentKeyWithEncryptsKey_DecryptsThatContentKey()
		{
			var builder = new MultipleDocumentKeyDocumentBuilder();
			var documentKey = builder.AddDocumentKey(KeyId1);

			builder.AddRecipient(TestHelpers.Certificate3WithPublicKey, documentKey);
			builder.AddContentKey(KeyId1, KeyValue1, documentKey);

			var document = CpixDocument.Load(new MemoryStream(builder.Build()), TestHelpers.Certificate3WithPrivateKey);

			Assert.True(document.ContentKeysAreReadable);
			Assert.Equal(KeyValue1, document.ContentKeys.Single().Value);

			// The library treats any encryptsKey as "several document keys" and does not extend such documents.
			Assert.Throws<InvalidOperationException>(() => document.ContentKeys.Add(TestHelpers.GenerateContentKey()));
		}

		[Fact]
		public void Load_WithDocumentKeyAlgorithmAttribute_Succeeds()
		{
			// CPIX 2.3 had DocumentKey@Algorithm and AWS SPEKE v2.1 still sends it in CPIX 2.4 documents.
			// The official 2.4 schema rejects it, but we accept and ignore it.
			var document = new CpixDocument();
			document.ContentKeys.Add(new ContentKey { Id = KeyId1, Value = KeyValue1 });
			document.Recipients.Add(new Recipient(TestHelpers.Certificate3WithPublicKey));

			var xml = TestHelpers.SaveToXml(document);
			var documentKey = (XmlElement)xml.SelectSingleNode("//cpix:DocumentKey", TestHelpers.CreateNamespaceManager(xml));
			documentKey.SetAttribute("Algorithm", "http://www.w3.org/2001/04/xmlenc#aes256-cbc");

			var buffer = new MemoryStream();
			xml.Save(buffer);
			buffer.Position = 0;

			var loaded = CpixDocument.Load(buffer, TestHelpers.Certificate3WithPrivateKey);

			Assert.True(loaded.ContentKeysAreReadable);
			Assert.Equal(KeyValue1, loaded.ContentKeys.Single().Value);

			// Single document key without encryptsKey: the document can still be extended.
			Assert.Null(Record.Exception(() => loaded.ContentKeys.Add(TestHelpers.GenerateContentKey())));
		}

		[Fact]
		public void Save_WithRecipients_WritesSingleDocumentKeyWithoutAlgorithmOrEncryptsKey()
		{
			var document = new CpixDocument();
			document.ContentKeys.Add(TestHelpers.GenerateContentKey());
			document.ContentKeys.Add(TestHelpers.GenerateContentKey());
			document.Recipients.Add(new Recipient(TestHelpers.Certificate3WithPublicKey));
			document.Recipients.Add(new Recipient(TestHelpers.Certificate4WithPublicKey));

			var xml = TestHelpers.SaveToXml(document);
			var namespaces = TestHelpers.CreateNamespaceManager(xml);

			foreach (XmlElement deliveryData in xml.SelectNodes("//cpix:DeliveryData", namespaces))
			{
				var documentKey = (XmlElement)deliveryData.SelectSingleNode("cpix:DocumentKey", namespaces);

				Assert.Single(deliveryData.SelectNodes("cpix:DocumentKey", namespaces).Cast<XmlNode>());
				Assert.False(documentKey.HasAttribute("Algorithm"));
				Assert.False(documentKey.HasAttribute("encryptsKey"));
			}
		}

		/// <summary>
		/// Builds an encrypted CPIX 2.4 document with any number of document keys, the way
		/// the specification describes it: one MAC key for the document, one AES-256-CBC
		/// document key per group of content keys, all encrypted for each recipient with RSA-OAEP.
		/// </summary>
		private sealed class MultipleDocumentKeyDocumentBuilder
		{
			private readonly byte[] _macKey = RandomBytes(64);
			private readonly List<DocumentKey> _documentKeys = new List<DocumentKey>();
			private readonly List<(X509Certificate2 Certificate, DocumentKey[] DocumentKeys)> _recipients = new List<(X509Certificate2, DocumentKey[])>();
			private readonly List<(Guid KeyId, byte[] Value, DocumentKey DocumentKey)> _contentKeys = new List<(Guid, byte[], DocumentKey)>();

			public sealed class DocumentKey
			{
				public byte[] Value { get; } = RandomBytes(32);
				public Guid? EncryptsKey { get; set; }
			}

			public DocumentKey AddDocumentKey(Guid? encryptsKey)
			{
				var documentKey = new DocumentKey { EncryptsKey = encryptsKey };
				_documentKeys.Add(documentKey);
				return documentKey;
			}

			public void AddRecipient(X509Certificate2 certificate, params DocumentKey[] documentKeys) => _recipients.Add((certificate, documentKeys));

			public void AddContentKey(Guid keyId, byte[] value, DocumentKey documentKey) => _contentKeys.Add((keyId, value, documentKey));

			public byte[] Build()
			{
				var xml = new StringBuilder();
				xml.Append("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
				xml.Append("<CPIX version=\"2.4\" xmlns=\"urn:dashif:org:cpix\" xmlns:ds=\"http://www.w3.org/2000/09/xmldsig#\" xmlns:enc=\"http://www.w3.org/2001/04/xmlenc#\" xmlns:pskc=\"urn:ietf:params:xml:ns:keyprov:pskc\">");

				xml.Append("<DeliveryDataList>");
				foreach (var (certificate, documentKeys) in _recipients)
				{
					var rsa = certificate.GetRSAPublicKey();

					xml.Append("<DeliveryData><DeliveryKey><ds:X509Data><ds:X509Certificate>");
					xml.Append(Convert.ToBase64String(certificate.GetRawCertData()));
					xml.Append("</ds:X509Certificate></ds:X509Data></DeliveryKey>");

					foreach (var documentKey in documentKeys)
					{
						xml.Append(documentKey.EncryptsKey.HasValue ? $"<DocumentKey encryptsKey=\"{documentKey.EncryptsKey}\">" : "<DocumentKey>");
						xml.Append("<Data><pskc:Secret><pskc:EncryptedValue>");
						AppendCipher(xml, Constants.RsaOaepAlgorithm, rsa.Encrypt(documentKey.Value, RSAEncryptionPadding.OaepSHA1));
						xml.Append("</pskc:EncryptedValue></pskc:Secret></Data></DocumentKey>");
					}

					xml.Append($"<MACMethod Algorithm=\"{Constants.HmacSha512Algorithm}\"><Key>");
					AppendCipher(xml, Constants.RsaOaepAlgorithm, rsa.Encrypt(_macKey, RSAEncryptionPadding.OaepSHA1));
					xml.Append("</Key></MACMethod></DeliveryData>");
				}
				xml.Append("</DeliveryDataList>");

				xml.Append("<ContentKeyList>");
				foreach (var (keyId, value, documentKey) in _contentKeys)
				{
					var iv = RandomBytes(16);
					byte[] encrypted;

					using (var aes = Aes.Create())
					{
						aes.Key = documentKey.Value;
						encrypted = aes.EncryptCbc(value, iv, PaddingMode.PKCS7);
					}

					var cipherValue = iv.Concat(encrypted).ToArray();

					byte[] mac;
					using (var hmac = new HMACSHA512(_macKey))
						mac = hmac.ComputeHash(cipherValue);

					xml.Append($"<ContentKey kid=\"{keyId}\"><Data><pskc:Secret><pskc:EncryptedValue>");
					AppendCipher(xml, Constants.Aes256CbcAlgorithm, cipherValue);
					xml.Append($"</pskc:EncryptedValue><pskc:ValueMAC>{Convert.ToBase64String(mac)}</pskc:ValueMAC></pskc:Secret></Data></ContentKey>");
				}
				xml.Append("</ContentKeyList>");

				xml.Append("</CPIX>");

				return Encoding.UTF8.GetBytes(xml.ToString());
			}

			private static void AppendCipher(StringBuilder xml, string algorithm, byte[] cipherValue)
			{
				xml.Append($"<enc:EncryptionMethod Algorithm=\"{algorithm}\" />");
				xml.Append($"<enc:CipherData><enc:CipherValue>{Convert.ToBase64String(cipherValue)}</enc:CipherValue></enc:CipherData>");
			}

			private static byte[] RandomBytes(int count)
			{
				var bytes = new byte[count];
				RandomNumberGenerator.Fill(bytes);
				return bytes;
			}
		}
	}
}

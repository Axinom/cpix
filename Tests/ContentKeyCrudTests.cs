using System;
using System.IO;
using System.Linq;
using System.Xml;
using Xunit;

namespace Axinom.Cpix.Tests
{
	public sealed class ContentKeyCrudTests
	{
		[Fact]
		public void AddContentKey_WithLoadedEmptyDocument_Succeeds()
		{
			var document = new CpixDocument();
			document = TestHelpers.Reload(document);

			document.ContentKeys.Add(TestHelpers.GenerateContentKey());
			document = TestHelpers.Reload(document);

			Assert.Single(document.ContentKeys);
		}

		[Fact]
		public void AddContentKey_WithLoadedDocumentAndExistingContentKey_Succeeds()
		{
			var document = new CpixDocument();
			document.ContentKeys.Add(TestHelpers.GenerateContentKey());
			document = TestHelpers.Reload(document);

			document.ContentKeys.Add(TestHelpers.GenerateContentKey());
			document = TestHelpers.Reload(document);

			Assert.Equal(2, document.ContentKeys.Count);
		}

		[Fact]
		public void AddContentKey_WithVariousValidData_Succeeds()
		{
			var document = new CpixDocument();

			Assert.Null(Record.Exception(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[Constants.ValidContentKeyLengthsInBytes.First()],
			})));
			Assert.Null(Record.Exception(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[Constants.ValidContentKeyLengthsInBytes.Last()],
			})));
			Assert.Null(Record.Exception(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[Constants.ValidContentKeyLengthsInBytes.First()],
				ExplicitIv = new byte[Constants.ContentKeyExplicitIvLengthInBytes]
			})));
			Assert.Null(Record.Exception(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[Constants.ValidContentKeyLengthsInBytes.First()],
				ExplicitIv = null
			})));
			Assert.Null(Record.Exception(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[Constants.ValidContentKeyLengthsInBytes.First()],
				CommonEncryptionScheme = "cenc"
			})));
			Assert.Null(Record.Exception(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[Constants.ValidContentKeyLengthsInBytes.First()],
				CommonEncryptionScheme = "cens"
			})));
			Assert.Null(Record.Exception(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[Constants.ValidContentKeyLengthsInBytes.First()],
				CommonEncryptionScheme = "cbc1"
			})));
			Assert.Null(Record.Exception(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[Constants.ValidContentKeyLengthsInBytes.First()],
				CommonEncryptionScheme = "cbcs"
			})));
			Assert.Null(Record.Exception(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = null
			})));

			// CPIX 2.4 also allows the HLS encryption methods.
			foreach (var hlsMethod in new[] { "AES-128", "SAMPLE-AES", "SAMPLE-AES-CTR" })
			{
				Assert.Null(Record.Exception(() => document.ContentKeys.Add(new ContentKey
				{
					Id = Guid.NewGuid(),
					Value = new byte[Constants.ValidContentKeyLengthsInBytes.First()],
					CommonEncryptionScheme = hlsMethod
				})));
			}

			Assert.Null(Record.Exception(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[Constants.ValidContentKeyLengthsInBytes.First()],
				ContentId = "content-1"
			})));
			Assert.Null(Record.Exception(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[Constants.ValidContentKeyLengthsInBytes.First()],
				HdcpData = new HdcpData { HlsHdcpLevel = "TYPE-1" }
			})));
			Assert.Null(Record.Exception(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[Constants.ValidContentKeyLengthsInBytes.First()],
				HdcpData = new HdcpData { OutputProtectionData = "<OutputProtection schemeIdUri=\"urn:mpeg:dash:outputprotection:hdcp:2016\" value=\"2.2\" xmlns=\"urn:mpeg:dash:schema:mpd:2011\" />" }
			})));
		}

		[Fact]
		public void AddContentKey_WithVariousInvalidData_Fails()
		{
			var document = new CpixDocument();

			Assert.Throws<InvalidCpixDataException>(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.Empty,
				Value = new byte[16]
			}));
			Assert.Throws<InvalidCpixDataException>(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[15]
			}));
			Assert.Throws<InvalidCpixDataException>(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[17]
			}));
			Assert.Throws<InvalidCpixDataException>(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[0]
			}));
			Assert.Throws<InvalidCpixDataException>(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[Constants.ValidContentKeyLengthsInBytes.First()],
				ExplicitIv = new byte[Constants.ContentKeyExplicitIvLengthInBytes + 1]
			}));
			Assert.Throws<InvalidCpixDataException>(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[Constants.ValidContentKeyLengthsInBytes.First()],
				ExplicitIv = new byte[0]
			}));
			Assert.Throws<InvalidCpixDataException>(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[Constants.ValidContentKeyLengthsInBytes.First()],
				CommonEncryptionScheme = ""
			}));
			Assert.Throws<InvalidCpixDataException>(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[Constants.ValidContentKeyLengthsInBytes.First()],
				CommonEncryptionScheme = "abcd"
			}));
			Assert.Throws<InvalidCpixDataException>(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[Constants.ValidContentKeyLengthsInBytes.First()],
				CommonEncryptionScheme = "aes-128"
			}));
			Assert.Throws<InvalidCpixDataException>(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[Constants.ValidContentKeyLengthsInBytes.First()],
				HdcpData = new HdcpData()
			}));
			Assert.Throws<InvalidCpixDataException>(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[Constants.ValidContentKeyLengthsInBytes.First()],
				HdcpData = new HdcpData { HlsHdcpLevel = "TYPE-2" }
			}));
			Assert.Throws<InvalidCpixDataException>(() => document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[Constants.ValidContentKeyLengthsInBytes.First()],
				HdcpData = new HdcpData { OutputProtectionData = "<OutputProtection>" }
			}));
		}

		[Fact]
		public void Load_WithUnknownCommonEncryptionScheme_Succeeds()
		{
			// The CPIX 2.4 schema allows any string, and we are lenient with documents made by others.
			const string Cpix = "<?xml version=\"1.0\" encoding=\"utf-8\"?><CPIX version=\"2.4\" xmlns=\"urn:dashif:org:cpix\" xmlns:pskc=\"urn:ietf:params:xml:ns:keyprov:pskc\"><ContentKeyList><ContentKey kid=\"f8c80c25-690f-4736-8132-430e5c6994ce\" commonEncryptionScheme=\"future-scheme\"><Data><pskc:Secret><pskc:PlainValue>AQIDBAUGBwgJCgECAwQFBg==</pskc:PlainValue></pskc:Secret></Data></ContentKey></ContentKeyList></CPIX>";

			var document = CpixDocument.Load(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(Cpix)));

			Assert.Equal("future-scheme", document.ContentKeys.Single().CommonEncryptionScheme);
		}

		[Fact]
		public void Save_WithDocumentContentIdAndContentKeyContentId_Fails()
		{
			var document = new CpixDocument { ContentId = "document" };
			document.ContentKeys.Add(new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[Constants.ValidContentKeyLengthsInBytes.First()],
				ContentId = "key"
			});

			var ex = Assert.Throws<InvalidCpixDataException>(() => document.Save(new MemoryStream()));
			Assert.Contains("mutually exclusive", ex.Message);
		}

		[Fact]
		public void Load_WithDocumentContentIdAndContentKeyContentId_Fails()
		{
			const string Cpix = "<?xml version=\"1.0\" encoding=\"utf-8\"?><CPIX contentId=\"document\" version=\"2.4\" xmlns=\"urn:dashif:org:cpix\" xmlns:pskc=\"urn:ietf:params:xml:ns:keyprov:pskc\"><ContentKeyList><ContentKey kid=\"f8c80c25-690f-4736-8132-430e5c6994ce\" contentId=\"key\"><Data><pskc:Secret><pskc:PlainValue>AQIDBAUGBwgJCgECAwQFBg==</pskc:PlainValue></pskc:Secret></Data></ContentKey></ContentKeyList></CPIX>";

			var ex = Assert.Throws<InvalidCpixDataException>(() => CpixDocument.Load(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(Cpix))));
			Assert.Contains("mutually exclusive", ex.Message);
		}

		[Fact]
		public void RoundTrip_WithCpix24ContentKeyData_LoadsExpectedKey()
		{
			var contentKey = new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[] { 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25 },
				ContentId = "content-1",
				CommonEncryptionScheme = "SAMPLE-AES",
				HdcpData = new HdcpData
				{
					HlsHdcpLevel = "TYPE-0",
					OutputProtectionData = "<OutputProtection schemeIdUri=\"urn:mpeg:dash:outputprotection:hdcp:2016\" value=\"1.4\" xmlns=\"urn:mpeg:dash:schema:mpd:2011\" />"
				}
			};

			var document = new CpixDocument();
			document.ContentKeys.Add(contentKey);
			document.ContentKeys.AddSignature(TestHelpers.Certificate1WithPrivateKey);

			document = TestHelpers.Reload(document);

			var loadedKey = document.ContentKeys.Single();

			Assert.Equal(contentKey.Value, loadedKey.Value);
			Assert.Equal(contentKey.ContentId, loadedKey.ContentId);
			Assert.Equal(contentKey.CommonEncryptionScheme, loadedKey.CommonEncryptionScheme);
			Assert.Equal(contentKey.HdcpData.HlsHdcpLevel, loadedKey.HdcpData.HlsHdcpLevel);
			Assert.Equal(contentKey.HdcpData.OutputProtectionData, loadedKey.HdcpData.OutputProtectionData);
		}

		[Fact]
		public void RoundTrip_WithHdcpDataAndEncryptedKey_LoadsExpectedKey()
		{
			// HDCPData comes before Data in the content key element, which also contains the encrypted value.
			var contentKey = new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[] { 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25 },
				HdcpData = new HdcpData { HlsHdcpLevel = "NONE" }
			};

			var document = new CpixDocument();
			document.ContentKeys.Add(contentKey);
			document.Recipients.Add(new Recipient(TestHelpers.Certificate3WithPublicKey));

			document = TestHelpers.Reload(document, new[] { TestHelpers.Certificate3WithPrivateKey });

			var loadedKey = document.ContentKeys.Single();

			Assert.Equal(contentKey.Value, loadedKey.Value);
			Assert.Equal("NONE", loadedKey.HdcpData.HlsHdcpLevel);
			Assert.Null(loadedKey.HdcpData.OutputProtectionData);
		}

		[Fact]
		public void Save_WithNullContentKeyValue_Succeeds()
		{
			var contentKey = TestHelpers.GenerateContentKey();
			
			// Make the content key value null.
			contentKey.Value = null;

			var document = new CpixDocument();
			document.ContentKeys.Add(contentKey);

			// CPIX document serialization should allow null content key values.
			Assert.Null(Record.Exception(() => document.Save(new MemoryStream())));

			var buffer = new MemoryStream();
			document.Save(buffer);
			buffer.Position = 0;

			var actualDocument = CpixDocument.Load(buffer);

			Assert.Single(actualDocument.ContentKeys);
			Assert.Null(actualDocument.ContentKeys.First().Value);
		}

		[Fact]
		public void Save_WithSneakilyCorruptedContentKey_Fails()
		{
			var contentKey = TestHelpers.GenerateContentKey();

			var document = new CpixDocument();
			// It will be validated here.
			document.ContentKeys.Add(contentKey);

			// Corrupt it after validation!
			contentKey.Value = new byte[5];

			// The corruption should still be caught.
			Assert.Throws<InvalidCpixDataException>(() => document.Save(new MemoryStream()));
		}

		[Fact]
		public void AddContentKey_Twice_Fails()
		{
			var contentKey = TestHelpers.GenerateContentKey();

			var document = new CpixDocument();
			document.ContentKeys.Add(contentKey);

			// Same instance.
			Assert.Throws<ArgumentException>(() => document.ContentKeys.Add(contentKey));

			// Same ID but different instance.
			Assert.ThrowsAny<Exception>(() => document.ContentKeys.Add(new ContentKey
			{
				Id = contentKey.Id,
				Value = contentKey.Value
			}));
		}

		[Fact]
		public void RemoveContentKey_WithNewWritableCollection_Succeeds()
		{
			var contentKey = TestHelpers.GenerateContentKey();

			var document = new CpixDocument();
			document.ContentKeys.Add(contentKey);
			document.ContentKeys.Remove(contentKey);
		}

		[Fact]
		public void RemoveContentKey_WithLoadedWritableCollection_Succeeds()
		{
			var contentKey = TestHelpers.GenerateContentKey();

			var document = new CpixDocument();
			document.ContentKeys.Add(contentKey);

			document = TestHelpers.Reload(document);

			document.ContentKeys.Remove(document.ContentKeys.Single());
		}

		[Fact]
		public void RemoveContentKey_WithUnknownContentKey_Succeeds()
		{
			var contentKey = TestHelpers.GenerateContentKey();

			var document = new CpixDocument();
			document.ContentKeys.Remove(contentKey);
		}

		[Fact]
		public void RoundTrip_WithSignedCollection_Succeeds()
		{
			var contentKey = TestHelpers.GenerateContentKey();

			var document = new CpixDocument();
			document.ContentKeys.Add(contentKey);
			document.ContentKeys.AddSignature(TestHelpers.Certificate1WithPrivateKey);

			document = TestHelpers.Reload(document);

			Assert.Single(document.ContentKeys);
		}

		[Fact]
		public void RoundTrip_WithSpecifyingOptionalData_LoadsExpectedKey()
		{
			var contentKey = new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[] { 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25 },
				ExplicitIv = new byte[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 }
			};

			var document = new CpixDocument();
			document.ContentKeys.Add(contentKey);

			document = TestHelpers.Reload(document);

			var loadedKey = document.ContentKeys.Single();

			Assert.Single(document.ContentKeys);
			Assert.Equal(contentKey.Id, loadedKey.Id);
			Assert.Equal(contentKey.Value, loadedKey.Value);
			Assert.Equal(contentKey.ExplicitIv, loadedKey.ExplicitIv);
		}

		[Fact]
		public void RoundTrip_WithoutSpecifyingOptionalData_LoadsExpectedKey()
		{
			var contentKey = new ContentKey
			{
				Id = Guid.NewGuid(),
				Value = new byte[] { 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25 }
			};

			var document = new CpixDocument();
			document.ContentKeys.Add(contentKey);

			document = TestHelpers.Reload(document);

			var loadedKey = document.ContentKeys.Single();

			Assert.Single(document.ContentKeys);
			Assert.Equal(contentKey.Id, loadedKey.Id);
			Assert.Equal(contentKey.Value, loadedKey.Value);
			Assert.Null(loadedKey.ExplicitIv);
		}
	}
}

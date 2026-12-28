using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Schema;
using Xunit;

namespace Axinom.Cpix.Tests
{
	public sealed class DrmSystemCrudTests
	{
		[Fact]
		public void AddDrmSystem_WithVariousValidData_Succeeds()
		{
			var document = new CpixDocument();

			Assert.Null(Record.Exception(() => document.DrmSystems.Add(new DrmSystem
			{
				SystemId = Guid.NewGuid(),
				KeyId = Guid.NewGuid()
			})));
			Assert.Null(Record.Exception(() => document.DrmSystems.Add(new DrmSystem
			{
				SystemId = Guid.NewGuid(),
				KeyId = Guid.NewGuid(),
				ContentProtectionData = "text is valid XML fragment"
			})));
			Assert.Null(Record.Exception(() => document.DrmSystems.Add(new DrmSystem
			{
				SystemId = Guid.NewGuid(),
				KeyId = Guid.NewGuid(),
				ContentProtectionData = "<root1>XML fragment</root1><root2>can have multiple roots</root2>"
			})));
			Assert.Null(Record.Exception(() => document.DrmSystems.Add(new DrmSystem
			{
				SystemId = Guid.NewGuid(),
				KeyId = Guid.NewGuid(),
				ContentProtectionData = "<declaredprefix:test xmlns:declaredprefix=\"urn:test\"></declaredprefix:test>"
			})));
			Assert.Null(Record.Exception(() => document.DrmSystems.Add(new DrmSystem
			{
				SystemId = Guid.NewGuid(),
				KeyId = Guid.NewGuid(),
				ContentProtectionData = "<pssh>data</pssh>",
				Robustness = "HW_SECURE_ALL"
			})));
			Assert.Null(Record.Exception(() => document.DrmSystems.Add(new DrmSystem
			{
				SystemId = Guid.NewGuid(),
				KeyId = Guid.NewGuid(),
				HlsAllowedCpc = "com.example.drm:SW/HW"
			})));
			Assert.Null(Record.Exception(() => document.DrmSystems.Add(new DrmSystem
			{
				SystemId = Guid.NewGuid(),
				KeyId = Guid.NewGuid(),
				Pssh = Convert.ToBase64String(new byte[] { 0x11, 0x22, 0xFF })
			})));
			Assert.Null(Record.Exception(() => document.DrmSystems.Add(new DrmSystem
			{
				SystemId = Guid.NewGuid(),
				KeyId = Guid.NewGuid(),
				HlsSignalingData = new HlsSignalingData()
			})));
			Assert.Null(Record.Exception(() => document.DrmSystems.Add(new DrmSystem
			{
				SystemId = Guid.NewGuid(),
				KeyId = Guid.NewGuid(),
				HlsSignalingData = new HlsSignalingData
				{
					MultiVariantPlaylistData = "test",
					MediaPlaylistData = "test"
				}
			})));
			Assert.Null(Record.Exception(() => document.DrmSystems.Add(new DrmSystem
			{
				SystemId = Guid.NewGuid(),
				KeyId = Guid.NewGuid(),
				SmoothStreamingProtectionHeaderData = "test"
			})));
		}

		[Fact]
		public void AddDrmSystem_WithVariousInvalidData_Fails()
		{
			var document = new CpixDocument();

			Assert.Throws<InvalidCpixDataException>(() => document.DrmSystems.Add(new DrmSystem
			{
				SystemId = Guid.Empty,
				KeyId = Guid.NewGuid()
			}));
			Assert.Throws<InvalidCpixDataException>(() => document.DrmSystems.Add(new DrmSystem
			{
				SystemId = Guid.NewGuid(),
				KeyId = Guid.Empty
			}));
			Assert.Throws<InvalidCpixDataException>(() => document.DrmSystems.Add(new DrmSystem
			{
				SystemId = Guid.NewGuid(),
				KeyId = Guid.NewGuid(),
				ContentProtectionData = "<bad></xmlfragment>"
			}));
			Assert.Throws<InvalidCpixDataException>(() => document.DrmSystems.Add(new DrmSystem
			{
				SystemId = Guid.NewGuid(),
				KeyId = Guid.NewGuid(),
				ContentProtectionData = "<undeclaredprefix:test></undeclaredprefix:test>"
			}));
			Assert.Throws<InvalidCpixDataException>(() => document.DrmSystems.Add(new DrmSystem
			{
				SystemId = Guid.NewGuid(),
				KeyId = Guid.NewGuid(),
				Pssh = "notbase64!"
			}));
			// Robustness is an attribute of the content protection data in CPIX.
			Assert.Throws<InvalidCpixDataException>(() => document.DrmSystems.Add(new DrmSystem
			{
				SystemId = Guid.NewGuid(),
				KeyId = Guid.NewGuid(),
				Robustness = "HW_SECURE_ALL"
			}));
		}

		[Fact]
		public void AddDrmSystem_WithIdenticalSystemIdAndKeyIdTwice_Fails()
		{
			var document = new CpixDocument();

			document.DrmSystems.Add(new DrmSystem
			{
				SystemId = Guid.NewGuid(),
				KeyId = Guid.NewGuid()
			});

			Assert.Throws<InvalidOperationException>(() => document.DrmSystems.Add(new DrmSystem
			{
				SystemId = document.DrmSystems.First().SystemId,
				KeyId = document.DrmSystems.First().KeyId
			}));
		}

		[Fact]
		public void Save_WithValidDrmSystem_Succeeds()
		{
			var document = new CpixDocument();

			document.ContentKeys.Add(TestHelpers.GenerateContentKey());

			document.DrmSystems.Add(new DrmSystem
			{
				SystemId = Guid.NewGuid(),
				KeyId = document.ContentKeys.First().Id,
				ContentProtectionData = "<pssh>data</pssh>",
				Robustness = "HW_SECURE_ALL",
				Pssh = Convert.ToBase64String(new byte[] { 0x11, 0x22, 0x33 }),
				HlsSignalingData = new HlsSignalingData
				{
					MultiVariantPlaylistData = "hlsmultivariantdata1",
					MediaPlaylistData = "hlsmediadata2"
				},
				HlsAllowedCpc = "com.example.drm:SW/HW",
				SmoothStreamingProtectionHeaderData = "smoothstreamingdata"
			});

			var buffer = new MemoryStream();
			Assert.Null(Record.Exception(() => document.Save(buffer)));

			buffer.Position = 0;
			TestHelpers.ValidateAgainstOfficialSchema(buffer);
		}

		[Fact]
		public void Save_WithMultiVariantPlaylistData_WritesMultiVariantPlaylistType()
		{
			var document = new CpixDocument();
			var contentKey = TestHelpers.GenerateContentKey();

			document.ContentKeys.Add(contentKey);
			document.DrmSystems.Add(new DrmSystem
			{
				SystemId = Guid.NewGuid(),
				KeyId = contentKey.Id,
				HlsSignalingData = new HlsSignalingData
				{
					MultiVariantPlaylistData = "multivariant",
					MediaPlaylistData = "media"
				}
			});

			var xml = TestHelpers.SaveToXml(document);
			var playlists = xml.SelectNodes("/cpix:CPIX/cpix:DRMSystemList/cpix:DRMSystem/cpix:HLSSignalingData/@playlist", TestHelpers.CreateNamespaceManager(xml))
				.Cast<XmlAttribute>()
				.Select(a => a.Value)
				.ToArray();

			Assert.Equal(new[] { "multiVariant", "media" }, playlists);
		}

		[Fact]
		public void Save_WithDrmSystemThatReferencesNonExistentContentKey_Fails()
		{
			var document = new CpixDocument();

			document.ContentKeys.Add(TestHelpers.GenerateContentKey());

			document.DrmSystems.Add(new DrmSystem
			{
				SystemId = Guid.NewGuid(),
				KeyId = Guid.NewGuid()
			});

			Assert.Throws<InvalidCpixDataException>(() => document.Save(new MemoryStream()));
		}

		[Fact]
		public void Load_WithCpixContainingDrmSystemElementThatReferencesNonExistentContentKey_Fails()
		{
			const string CpixWithDrmSystemReferencingNonExistentContentKey = "PD94bWwgdmVyc2lvbj0iMS4wIiBlbmNvZGluZz0idXRmLTgiPz48Q1BJWCB4bWxuczp4c2k9Imh0dHA6Ly93d3cudzMub3JnLzIwMDEvWE1MU2NoZW1hLWluc3RhbmNlIiB4bWxuczp4c2Q9Imh0dHA6Ly93d3cudzMub3JnLzIwMDEvWE1MU2NoZW1hIiB4bWxucz0idXJuOmRhc2hpZjpvcmc6Y3BpeCIgeG1sbnM6ZHM9Imh0dHA6Ly93d3cudzMub3JnLzIwMDAvMDkveG1sZHNpZyMiIHhtbG5zOmVuYz0iaHR0cDovL3d3dy53My5vcmcvMjAwMS8wNC94bWxlbmMjIiB4bWxuczpwc2tjPSJ1cm46aWV0ZjpwYXJhbXM6eG1sOm5zOmtleXByb3Y6cHNrYyI+PENvbnRlbnRLZXlMaXN0PjxDb250ZW50S2V5IGtpZD0iZTVlMjE1YmMtYmMwZS00NzZkLTg0MmYtZmExMjQyMDQzMDIwIj48RGF0YT48cHNrYzpTZWNyZXQ+PHBza2M6UGxhaW5WYWx1ZT5meitmZnpLTldwbm84Ymt3UWM1V0FnPT08L3Bza2M6UGxhaW5WYWx1ZT48L3Bza2M6U2VjcmV0PjwvRGF0YT48L0NvbnRlbnRLZXk+PC9Db250ZW50S2V5TGlzdD48RFJNU3lzdGVtTGlzdD48RFJNU3lzdGVtIHN5c3RlbUlkPSJhYzRmMDc3Ny1jOTU0LTRjMjEtYjdiNC0xOWM2MTMxYTQyOGYiIGtpZD0iNTY5YjdlNTUtMDMxNy00NTg5LTg4YWEtYmI3OGRiODA2Zjg4Ij48Q29udGVudFByb3RlY3Rpb25EYXRhPlBIUmxjM1ErUEM5MFpYTjBQZz09PC9Db250ZW50UHJvdGVjdGlvbkRhdGE+PC9EUk1TeXN0ZW0+PC9EUk1TeXN0ZW1MaXN0PjwvQ1BJWD4=";

			var ex = Assert.Throws<InvalidCpixDataException>(() =>
				CpixDocument.Load(new MemoryStream(Convert.FromBase64String(CpixWithDrmSystemReferencingNonExistentContentKey))));

			Assert.Contains("keys referenced by DRM system", ex.Message);
		}

		[Fact]
		public void Load_WithCpixContainingMultipleDrmSystemsWithIdenticalSystemIdAndKeyId_Fails()
		{
			const string CpixWithInvalidDrmSystems = "<?xml version=\"1.0\" encoding=\"utf-8\"?><CPIX xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\" xmlns=\"urn:dashif:org:cpix\" xmlns:ds=\"http://www.w3.org/2000/09/xmldsig#\" xmlns:enc=\"http://www.w3.org/2001/04/xmlenc#\" xmlns:pskc=\"urn:ietf:params:xml:ns:keyprov:pskc\"><ContentKeyList><ContentKey kid=\"f8c80c25-690f-4736-8132-430e5c6994ce\"><Data><pskc:Secret><pskc:PlainValue>AQIDBAUGBwgJCgECAwQFBg==</pskc:PlainValue></pskc:Secret></Data></ContentKey></ContentKeyList><DRMSystemList><DRMSystem systemId=\"edef8ba9-79d6-4ace-a3c8-27dcd51d21ed\" kid=\"f8c80c25-690f-4736-8132-430e5c6994ce\"></DRMSystem><DRMSystem systemId=\"edef8ba9-79d6-4ace-a3c8-27dcd51d21ed\" kid=\"f8c80c25-690f-4736-8132-430e5c6994ce\"></DRMSystem></DRMSystemList></CPIX>";

			var ex = Assert.Throws<InvalidCpixDataException>(() =>
				CpixDocument.Load(new MemoryStream(Encoding.UTF8.GetBytes(CpixWithInvalidDrmSystems))));

			Assert.Contains("multiple DRM system signaling entries", ex.Message);
		}

		[Fact]
		public void Load_WithCpixContainingSingleHlsSignalingDataElementWithoutPlaylistAttribute_SucceedsWithDataInterpretedAsMediaPlaylistData()
		{
			const string CpixWithHlsSignalingDataWithoutPlaylistAttribute = "<?xml version=\"1.0\" encoding=\"utf-8\"?><CPIX xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\" xmlns=\"urn:dashif:org:cpix\" xmlns:ds=\"http://www.w3.org/2000/09/xmldsig#\" xmlns:enc=\"http://www.w3.org/2001/04/xmlenc#\" xmlns:pskc=\"urn:ietf:params:xml:ns:keyprov:pskc\"><ContentKeyList><ContentKey kid=\"f8c80c25-690f-4736-8132-430e5c6994ce\"><Data><pskc:Secret><pskc:PlainValue>AQIDBAUGBwgJCgECAwQFBg==</pskc:PlainValue></pskc:Secret></Data></ContentKey></ContentKeyList><DRMSystemList><DRMSystem systemId=\"edef8ba9-79d6-4ace-a3c8-27dcd51d21ed\" kid=\"f8c80c25-690f-4736-8132-430e5c6994ce\"><HLSSignalingData>YWE=</HLSSignalingData></DRMSystem></DRMSystemList></CPIX>";

			var document = CpixDocument.Load(new MemoryStream(Encoding.UTF8.GetBytes(CpixWithHlsSignalingDataWithoutPlaylistAttribute)));
			var drmSystem = document.DrmSystems.First();

			Assert.NotNull(drmSystem.HlsSignalingData.MediaPlaylistData);
			Assert.Null(drmSystem.HlsSignalingData.MultiVariantPlaylistData);
		}

		[Fact]
		public void Load_WithCpixContainingMultiVariantPlaylistData_Succeeds()
		{
			const string Cpix = "<?xml version=\"1.0\" encoding=\"utf-8\"?><CPIX version=\"2.4\" xmlns=\"urn:dashif:org:cpix\" xmlns:pskc=\"urn:ietf:params:xml:ns:keyprov:pskc\"><ContentKeyList><ContentKey kid=\"f8c80c25-690f-4736-8132-430e5c6994ce\"><Data><pskc:Secret><pskc:PlainValue>AQIDBAUGBwgJCgECAwQFBg==</pskc:PlainValue></pskc:Secret></Data></ContentKey></ContentKeyList><DRMSystemList><DRMSystem systemId=\"edef8ba9-79d6-4ace-a3c8-27dcd51d21ed\" kid=\"f8c80c25-690f-4736-8132-430e5c6994ce\"><HLSSignalingData playlist=\"multiVariant\">bXVsdGk=</HLSSignalingData><HLSSignalingData playlist=\"media\">bWVkaWE=</HLSSignalingData></DRMSystem></DRMSystemList></CPIX>";

			var document = CpixDocument.Load(new MemoryStream(Encoding.UTF8.GetBytes(Cpix)));
			var drmSystem = document.DrmSystems.Single();

			Assert.Equal("multi", drmSystem.HlsSignalingData.MultiVariantPlaylistData);
			Assert.Equal("media", drmSystem.HlsSignalingData.MediaPlaylistData);
		}

		[Fact]
		public void Load_WithCpixContainingLegacyMasterPlaylistData_SucceedsWithDataInterpretedAsMultiVariantPlaylistData()
		{
			// CPIX 2.3 called the multiVariant playlist "master", and AWS SPEKE v2.1 still sends
			// "master" in CPIX 2.4 documents. The official 2.4 schema rejects it, but we accept it.
			const string Cpix = "<?xml version=\"1.0\" encoding=\"utf-8\"?><CPIX version=\"2.4\" xmlns=\"urn:dashif:org:cpix\" xmlns:pskc=\"urn:ietf:params:xml:ns:keyprov:pskc\"><ContentKeyList><ContentKey kid=\"f8c80c25-690f-4736-8132-430e5c6994ce\"><Data><pskc:Secret><pskc:PlainValue>AQIDBAUGBwgJCgECAwQFBg==</pskc:PlainValue></pskc:Secret></Data></ContentKey></ContentKeyList><DRMSystemList><DRMSystem systemId=\"edef8ba9-79d6-4ace-a3c8-27dcd51d21ed\" kid=\"f8c80c25-690f-4736-8132-430e5c6994ce\"><HLSSignalingData playlist=\"master\">bXVsdGk=</HLSSignalingData><HLSSignalingData playlist=\"media\">bWVkaWE=</HLSSignalingData></DRMSystem></DRMSystemList></CPIX>";

			var document = CpixDocument.Load(new MemoryStream(Encoding.UTF8.GetBytes(Cpix)));
			var drmSystem = document.DrmSystems.Single();

			Assert.Equal("multi", drmSystem.HlsSignalingData.MultiVariantPlaylistData);
			Assert.Equal("media", drmSystem.HlsSignalingData.MediaPlaylistData);

			// The loaded element passes through unchanged when the document is saved again.
			document.ContentKeyPeriods.Add(new ContentKeyPeriod { Id = "period1", Index = 1 });
			var reloaded = TestHelpers.Reload(document, validateAgainstOfficialSchema: false);
			Assert.Equal("multi", reloaded.DrmSystems.Single().HlsSignalingData.MultiVariantPlaylistData);
		}

		[Fact]
		public void Load_WithCpixContainingBothMasterAndMultiVariantPlaylistData_Fails()
		{
			const string Cpix = "<?xml version=\"1.0\" encoding=\"utf-8\"?><CPIX version=\"2.4\" xmlns=\"urn:dashif:org:cpix\" xmlns:pskc=\"urn:ietf:params:xml:ns:keyprov:pskc\"><ContentKeyList><ContentKey kid=\"f8c80c25-690f-4736-8132-430e5c6994ce\"><Data><pskc:Secret><pskc:PlainValue>AQIDBAUGBwgJCgECAwQFBg==</pskc:PlainValue></pskc:Secret></Data></ContentKey></ContentKeyList><DRMSystemList><DRMSystem systemId=\"edef8ba9-79d6-4ace-a3c8-27dcd51d21ed\" kid=\"f8c80c25-690f-4736-8132-430e5c6994ce\"><HLSSignalingData playlist=\"master\">YWE=</HLSSignalingData><HLSSignalingData playlist=\"multiVariant\">YWE=</HLSSignalingData></DRMSystem></DRMSystemList></CPIX>";

			var ex = Assert.Throws<InvalidCpixDataException>(() => CpixDocument.Load(new MemoryStream(Encoding.UTF8.GetBytes(Cpix))));

			Assert.Contains("only one HLSSignalingData element for the multiVariant playlist", ex.Message);
		}

		[Fact]
		public void Load_WithCpixContainingRobustnessWithoutContentProtectionData_Succeeds()
		{
			// Lenient on load: the schema allows an empty ContentProtectionData element with only the robustness attribute.
			const string Cpix = "<?xml version=\"1.0\" encoding=\"utf-8\"?><CPIX version=\"2.4\" xmlns=\"urn:dashif:org:cpix\" xmlns:pskc=\"urn:ietf:params:xml:ns:keyprov:pskc\"><ContentKeyList><ContentKey kid=\"f8c80c25-690f-4736-8132-430e5c6994ce\"><Data><pskc:Secret><pskc:PlainValue>AQIDBAUGBwgJCgECAwQFBg==</pskc:PlainValue></pskc:Secret></Data></ContentKey></ContentKeyList><DRMSystemList><DRMSystem systemId=\"edef8ba9-79d6-4ace-a3c8-27dcd51d21ed\" kid=\"f8c80c25-690f-4736-8132-430e5c6994ce\"><ContentProtectionData robustness=\"HW_SECURE_ALL\"></ContentProtectionData></DRMSystem></DRMSystemList></CPIX>";

			var document = CpixDocument.Load(new MemoryStream(Encoding.UTF8.GetBytes(Cpix)));
			var drmSystem = document.DrmSystems.Single();

			Assert.Null(drmSystem.ContentProtectionData);
			Assert.Equal("HW_SECURE_ALL", drmSystem.Robustness);
		}

		[Theory]
		[InlineData("<URIExtXKey>YmxhaA==</URIExtXKey>")]
		[InlineData("<HDSSignalingData>YmxhaA==</HDSSignalingData>")]
		public void Load_WithCpixContainingElementRemovedInCpix24_Fails(string removedElement)
		{
			// CPIX 2.4 removed URIExtXKey and HDSSignalingData. Use Axinom.Cpix.V23 for such documents.
			var cpix = "<?xml version=\"1.0\" encoding=\"utf-8\"?><CPIX xmlns=\"urn:dashif:org:cpix\" xmlns:pskc=\"urn:ietf:params:xml:ns:keyprov:pskc\"><ContentKeyList><ContentKey kid=\"f09e2753-9ea1-4621-a037-653eb09cb2e7\"><Data><pskc:Secret><pskc:PlainValue>AQIDBAUGBwgJCgECAwQFBg==</pskc:PlainValue></pskc:Secret></Data></ContentKey></ContentKeyList><DRMSystemList><DRMSystem systemId=\"94ce86fb-07ff-4f43-adb8-93d2fa968ca2\" kid=\"f09e2753-9ea1-4621-a037-653eb09cb2e7\">" + removedElement + "</DRMSystem></DRMSystemList></CPIX>";

			Assert.Throws<XmlSchemaValidationException>(() => CpixDocument.Load(new MemoryStream(Encoding.UTF8.GetBytes(cpix))));
		}

		[Fact]
		public void Load_WithCpixContainingManyHlsSignalingDataElementsAndOneWithoutPlaylistAttribute_Fails()
		{
			const string CpixWithOneSignalingDataElementWithoutPlaylistAttribute = "<?xml version=\"1.0\" encoding=\"utf-8\"?><CPIX xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\" xmlns=\"urn:dashif:org:cpix\" xmlns:ds=\"http://www.w3.org/2000/09/xmldsig#\" xmlns:enc=\"http://www.w3.org/2001/04/xmlenc#\" xmlns:pskc=\"urn:ietf:params:xml:ns:keyprov:pskc\"><ContentKeyList><ContentKey kid=\"f8c80c25-690f-4736-8132-430e5c6994ce\"><Data><pskc:Secret><pskc:PlainValue>AQIDBAUGBwgJCgECAwQFBg==</pskc:PlainValue></pskc:Secret></Data></ContentKey></ContentKeyList><DRMSystemList><DRMSystem systemId=\"edef8ba9-79d6-4ace-a3c8-27dcd51d21ed\" kid=\"f8c80c25-690f-4736-8132-430e5c6994ce\"><HLSSignalingData playlist=\"master\">YWE=</HLSSignalingData><HLSSignalingData>YWE=</HLSSignalingData></DRMSystem></DRMSystemList></CPIX>";

			var ex = Assert.Throws<InvalidCpixDataException>(() =>
				CpixDocument.Load(new MemoryStream(Encoding.UTF8.GetBytes(CpixWithOneSignalingDataElementWithoutPlaylistAttribute))));

			Assert.Contains("only one HLSSignalingData element", ex.Message);
		}

		[Fact]
		public void RoundTrip_WithSignedDrmSystemCollection_Succeeds()
		{
			var document = new CpixDocument();

			var contentKey = TestHelpers.GenerateContentKey();

			var drmSystem = new DrmSystem
			{
				SystemId = Guid.NewGuid(),
				KeyId = contentKey.Id,
				ContentProtectionData = "<pssh>data</pssh>",
				Robustness = "HW_SECURE_ALL",
				Pssh = Convert.ToBase64String(new byte[] { 0x11, 0x22, 0x33 }),
				HlsSignalingData = new HlsSignalingData
				{
					MultiVariantPlaylistData = "hlsmultivariantdata1",
					MediaPlaylistData = "hlsmediadata2"
				},
				HlsAllowedCpc = "com.example.drm:SW/HW",
				SmoothStreamingProtectionHeaderData = "smoothstreamingdata"
			};

			document.ContentKeys.Add(contentKey);
			document.DrmSystems.Add(drmSystem);
			document.DrmSystems.AddSignature(TestHelpers.Certificate1WithPrivateKey);
			document = TestHelpers.Reload(document);

			Assert.Single(document.ContentKeys);
			Assert.Single(document.DrmSystems);
			Assert.Equal(drmSystem.SystemId, document.DrmSystems.First().SystemId);
			Assert.Equal(drmSystem.KeyId, document.DrmSystems.First().KeyId);
			Assert.Equal(drmSystem.ContentProtectionData, document.DrmSystems.First().ContentProtectionData);
			Assert.Equal(drmSystem.Robustness, document.DrmSystems.First().Robustness);
			Assert.Equal(drmSystem.Pssh, document.DrmSystems.First().Pssh);
			Assert.Equal(drmSystem.HlsSignalingData.MultiVariantPlaylistData, document.DrmSystems.First().HlsSignalingData.MultiVariantPlaylistData);
			Assert.Equal(drmSystem.HlsSignalingData.MediaPlaylistData, document.DrmSystems.First().HlsSignalingData.MediaPlaylistData);
			Assert.Equal(drmSystem.HlsAllowedCpc, document.DrmSystems.First().HlsAllowedCpc);
			Assert.Equal(drmSystem.SmoothStreamingProtectionHeaderData, document.DrmSystems.First().SmoothStreamingProtectionHeaderData);
		}
	}
}
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Schema;
using Xunit;

namespace Axinom.Cpix.Tests
{
	public sealed class ContentKeyPeriodCrudTests
	{
		[Fact]
		public void AddContentKeyPeriod_WithLoadedEmptyDocument_Succeeds()
		{
			var document = new CpixDocument();
			document = TestHelpers.Reload(document);

			document.ContentKeyPeriods.Add(new ContentKeyPeriod { Index = 1 });
			document = TestHelpers.Reload(document);

			Assert.Single(document.ContentKeyPeriods);
		}

		[Fact]
		public void AddContentKeyPeriod_WithLoadedDocumentWithExistingContentKeyPeriod_Succeeds()
		{
			var document = new CpixDocument();
			document.ContentKeyPeriods.Add(new ContentKeyPeriod { Index = 1 });
			document = TestHelpers.Reload(document);

			document.ContentKeyPeriods.Add(new ContentKeyPeriod { Index = 2 });
			document = TestHelpers.Reload(document);

			Assert.Equal(2, document.ContentKeyPeriods.Count);
		}

		private static readonly DateTimeOffset SomeTime = new DateTimeOffset(2026, 12, 28, 10, 0, 0, TimeSpan.Zero);

		public static TheoryData<ContentKeyPeriod> ValidContentKeyPeriods => new TheoryData<ContentKeyPeriod>
		{
			new ContentKeyPeriod { Index = 1 },
			new ContentKeyPeriod { Index = 0 },
			new ContentKeyPeriod { Index = uint.MaxValue },
			new ContentKeyPeriod { Label = "scte35-event-1234" },
			new ContentKeyPeriod { Index = 1, Label = "label" },
			new ContentKeyPeriod { Start = SomeTime, End = SomeTime.AddHours(1) },
			new ContentKeyPeriod { Id = "test", Start = SomeTime, End = SomeTime.AddHours(1) },
			// AWS SPEKE v2.1 (live key rotation) sends the index together with start and end.
			new ContentKeyPeriod { Index = 1, Start = SomeTime, End = SomeTime.AddHours(1) },
			new ContentKeyPeriod { Start = SomeTime, Duration = TimeSpan.FromHours(1) },
			new ContentKeyPeriod { StartOffset = TimeSpan.Zero, EndOffset = TimeSpan.FromMinutes(10) },
			new ContentKeyPeriod { StartOffset = TimeSpan.FromMinutes(10), Duration = TimeSpan.FromMinutes(10) },
			new ContentKeyPeriod { Index = 3, Label = "label", StartOffset = TimeSpan.FromMinutes(10), Duration = TimeSpan.FromMinutes(10) },
		};

		[Theory]
		[MemberData(nameof(ValidContentKeyPeriods))]
		public void AddContentKeyPeriod_WithVariousValidData_Succeeds(ContentKeyPeriod contentKeyPeriod)
		{
			var document = new CpixDocument();

			document.ContentKeyPeriods.Add(contentKeyPeriod);

			// Also checks that the saved document is valid according to the official schema.
			Assert.Single(TestHelpers.Reload(document).ContentKeyPeriods);
		}

		public static TheoryData<ContentKeyPeriod> InvalidContentKeyPeriods => new TheoryData<ContentKeyPeriod>
		{
			new ContentKeyPeriod { },
			new ContentKeyPeriod { Id = "onlyid" },
			// Incomplete combinations of time attributes.
			new ContentKeyPeriod { Start = SomeTime },
			new ContentKeyPeriod { End = SomeTime },
			new ContentKeyPeriod { Index = 1, Start = SomeTime },
			new ContentKeyPeriod { Index = 1, End = SomeTime },
			new ContentKeyPeriod { StartOffset = TimeSpan.Zero },
			new ContentKeyPeriod { EndOffset = TimeSpan.FromMinutes(1) },
			new ContentKeyPeriod { Duration = TimeSpan.FromMinutes(1) },
			new ContentKeyPeriod { Label = "label", Duration = TimeSpan.FromMinutes(1) },
			// End and endOffset are mutually exclusive with duration.
			new ContentKeyPeriod { Start = SomeTime, End = SomeTime.AddHours(1), Duration = TimeSpan.FromHours(1) },
			new ContentKeyPeriod { StartOffset = TimeSpan.Zero, EndOffset = TimeSpan.FromMinutes(1), Duration = TimeSpan.FromMinutes(1) },
			// Live and VOD attributes cannot be mixed.
			new ContentKeyPeriod { Start = SomeTime, EndOffset = TimeSpan.FromMinutes(1) },
			new ContentKeyPeriod { StartOffset = TimeSpan.Zero, End = SomeTime },
			new ContentKeyPeriod { Start = SomeTime, End = SomeTime.AddHours(1), StartOffset = TimeSpan.Zero, EndOffset = TimeSpan.FromMinutes(1) },
			// Empty or reversed periods.
			new ContentKeyPeriod { Start = SomeTime, End = SomeTime },
			new ContentKeyPeriod { Start = SomeTime, End = SomeTime.AddHours(-1) },
			new ContentKeyPeriod { StartOffset = TimeSpan.FromMinutes(1), EndOffset = TimeSpan.FromMinutes(1) },
			new ContentKeyPeriod { Start = SomeTime, Duration = TimeSpan.Zero },
			new ContentKeyPeriod { Start = SomeTime, Duration = TimeSpan.FromMinutes(-1) },
			new ContentKeyPeriod { StartOffset = TimeSpan.FromMinutes(-1), Duration = TimeSpan.FromMinutes(1) },
			// Index range.
			new ContentKeyPeriod { Index = -1 },
			new ContentKeyPeriod { Index = (long)uint.MaxValue + 1 },
		};

		[Theory]
		[MemberData(nameof(InvalidContentKeyPeriods))]
		public void AddContentKeyPeriod_WithVariousInvalidData_Fails(ContentKeyPeriod contentKeyPeriod)
		{
			var document = new CpixDocument();

			Assert.Throws<InvalidCpixDataException>(() => document.ContentKeyPeriods.Add(contentKeyPeriod));
		}

		[Fact]
		public void Save_WithSneakilyCorruptedContentKeyPeriod_Fails()
		{
			var contentKeyPeriod = new ContentKeyPeriod { Index = 1 };

			var document = new CpixDocument();
			// It will be validated here.
			document.ContentKeyPeriods.Add(contentKeyPeriod);

			// Corrupt it after validation!
			contentKeyPeriod.Index = null;

			// The corruption should still be caught.
			var ex = Assert.Throws<InvalidCpixDataException>(() => document.Save(new MemoryStream()));
			Assert.Contains("must have an index, a label, or one of the allowed combinations", ex.Message);
		}

		[Fact]
		public void RemoveContentKeyPeriod_WithNewWritableCollection_Succeeds()
		{
			var contentKeyPeriod = new ContentKeyPeriod { Index = 1 };

			var document = new CpixDocument();
			document.ContentKeyPeriods.Add(contentKeyPeriod);
			document.ContentKeyPeriods.Remove(contentKeyPeriod);

			Assert.Empty(document.ContentKeyPeriods);
		}

		[Fact]
		public void RemoveContentKeyPeriod_WithLoadedWritableCollection_Succeeds()
		{
			var contentKeyPeriod = new ContentKeyPeriod { Index = 1 };

			var document = new CpixDocument();
			document.ContentKeyPeriods.Add(contentKeyPeriod);
			document = TestHelpers.Reload(document);
			document.ContentKeyPeriods.Remove(document.ContentKeyPeriods.Single());

			Assert.Empty(document.ContentKeyPeriods);
		}

		[Theory]
		[InlineData(null)]
		[InlineData("start=\"2020-09-02T18:40:49.4082171\"")]
		[InlineData("end=\"2020-09-02T18:40:49.4082171\"")]
		[InlineData("index=\"1\" start=\"2020-09-02T18:40:49.4082171\"")]
		[InlineData("index=\"1\" end=\"2020-09-02T18:40:49.4082171\"")]
		[InlineData("startOffset=\"PT0S\"")]
		[InlineData("duration=\"PT10M\"")]
		[InlineData("start=\"2020-09-02T18:40:49Z\" end=\"2020-09-02T19:40:49Z\" duration=\"PT1H\"")]
		[InlineData("start=\"2020-09-02T18:40:49Z\" endOffset=\"PT10M\"")]
		public void Load_WithCpixContainingContentKeyPeriodWithInvalidAttributeCombination_Fails(string invalidContentKeyPeriodAttributeSet)
		{
			const string cpixTemplate = "<?xml version=\"1.0\" encoding=\"utf-8\"?><CPIX xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\" xmlns=\"urn:dashif:org:cpix\" xmlns:ds=\"http://www.w3.org/2000/09/xmldsig#\" xmlns:enc=\"http://www.w3.org/2001/04/xmlenc#\" xmlns:pskc=\"urn:ietf:params:xml:ns:keyprov:pskc\"><ContentKeyPeriodList><ContentKeyPeriod {0} /></ContentKeyPeriodList></CPIX>";

			var cpix = string.Format(cpixTemplate, invalidContentKeyPeriodAttributeSet);

			var ex = Assert.Throws<InvalidCpixDataException>(() => CpixDocument.Load(new MemoryStream(Encoding.UTF8.GetBytes(cpix))));
			Assert.Contains("A content key period must", ex.Message);
		}

		[Fact]
		public void Load_WithCpixContainingVodContentKeyPeriods_ParsesDurations()
		{
			var document = CpixDocument.Load(new MemoryStream(Encoding.UTF8.GetBytes("<?xml version=\"1.0\" encoding=\"utf-8\"?><CPIX version=\"2.4\" xmlns=\"urn:dashif:org:cpix\"><ContentKeyPeriodList><ContentKeyPeriod id=\"p1\" label=\"first\" startOffset=\"PT0S\" endOffset=\"PT1H30M\" /><ContentKeyPeriod id=\"p2\" startOffset=\"PT1H30M\" duration=\"PT45.5S\" /></ContentKeyPeriodList></CPIX>")));

			var period1 = document.ContentKeyPeriods.ElementAt(0);
			Assert.Equal("first", period1.Label);
			Assert.Equal(TimeSpan.Zero, period1.StartOffset);
			Assert.Equal(TimeSpan.FromMinutes(90), period1.EndOffset);

			var period2 = document.ContentKeyPeriods.ElementAt(1);
			Assert.Equal(TimeSpan.FromMinutes(90), period2.StartOffset);
			Assert.Equal(TimeSpan.FromSeconds(45.5), period2.Duration);
		}

		[Fact]
		public void Load_WithAwsSpekeV21KeyRotationRequest_LoadsAndEchoesPeriodUnchanged()
		{
			// Based on the request in AWS's SPEKE v2.1 test suite (test_v2_1_content_key_period.py):
			// MediaPackage sends the index together with start and end, and requires the key
			// server to return start and end unchanged.
			const string Start = "2026-09-23T10:00:00.000000Z";
			const string End = "2026-09-23T10:05:00.000000Z";

			var cpix = "<?xml version=\"1.0\" encoding=\"utf-8\"?><cpix:CPIX xmlns:cpix=\"urn:dashif:org:cpix\" xmlns:pskc=\"urn:ietf:params:xml:ns:keyprov:pskc\" contentId=\"abc123\" version=\"2.4\">" +
				"<cpix:ContentKeyList><cpix:ContentKey kid=\"4cf9fd3f-4c38-4c8c-8a1b-0e8c4b7d4a01\" commonEncryptionScheme=\"cbcs\" /></cpix:ContentKeyList>" +
				"<cpix:ContentKeyPeriodList><cpix:ContentKeyPeriod id=\"keyPeriod_1\" index=\"11425\" start=\"" + Start + "\" end=\"" + End + "\" /></cpix:ContentKeyPeriodList>" +
				"<cpix:ContentKeyUsageRuleList><cpix:ContentKeyUsageRule kid=\"4cf9fd3f-4c38-4c8c-8a1b-0e8c4b7d4a01\" intendedTrackType=\"ALL\"><cpix:KeyPeriodFilter periodId=\"keyPeriod_1\" /></cpix:ContentKeyUsageRule></cpix:ContentKeyUsageRuleList>" +
				"</cpix:CPIX>";

			var document = CpixDocument.Load(new MemoryStream(Encoding.UTF8.GetBytes(cpix)));

			var period = document.ContentKeyPeriods.Single();
			Assert.Equal(11425, period.Index);
			Assert.Equal(DateTimeOffset.Parse(Start), period.Start);
			Assert.Equal(DateTimeOffset.Parse(End), period.End);

			// A key server replaces the content keys with ones that have values, as KeyService does.
			var contentKey = document.ContentKeys.Single();
			var usageRule = document.UsageRules.Single();
			document.UsageRules.Clear();
			document.ContentKeys.Clear();
			document.ContentKeys.Add(new ContentKey { Id = contentKey.Id, Value = TestHelpers.GenerateKeyData().Item2, CommonEncryptionScheme = "cbcs" });
			document.UsageRules.Add(usageRule);

			var xml = TestHelpers.SaveToXml(document);
			var savedPeriod = (XmlElement)xml.SelectSingleNode("/cpix:CPIX/cpix:ContentKeyPeriodList/cpix:ContentKeyPeriod", TestHelpers.CreateNamespaceManager(xml));

			Assert.Equal(Start, savedPeriod.GetAttribute("start"));
			Assert.Equal(End, savedPeriod.GetAttribute("end"));
			Assert.Equal("11425", savedPeriod.GetAttribute("index"));
		}

		[Fact]
		public void Save_WithCpixContainingInvalidContentKeyPeriodIdValue_FailsSchemaValidation()
		{
			var document = new CpixDocument();
			document.ContentKeyPeriods.Add(new ContentKeyPeriod { Id = "1cannotstartwithnumber", Index = 1 });

			var ex = Assert.Throws<XmlSchemaValidationException>(() => document.Save(new MemoryStream()));
			Assert.Contains("invalid according to its datatype", ex.Message);
		}

		[Fact]
		public void Load_WithCpixContainingInvalidContentKeyPeriodIdValue_FailsSchemaValidation()
		{
			var ex = Assert.Throws<XmlSchemaValidationException>(() =>
				CpixDocument.Load(new MemoryStream(Encoding.UTF8.GetBytes("<?xml version=\"1.0\" encoding=\"utf-8\"?><CPIX xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\" xmlns=\"urn:dashif:org:cpix\" xmlns:ds=\"http://www.w3.org/2000/09/xmldsig#\" xmlns:enc=\"http://www.w3.org/2001/04/xmlenc#\" xmlns:pskc=\"urn:ietf:params:xml:ns:keyprov:pskc\"><ContentKeyPeriodList><ContentKeyPeriod id=\"1cannotstartwithnumber\" index=\"1\" /></ContentKeyPeriodList></CPIX>"))));

			Assert.Contains("invalid according to its datatype", ex.Message);
		}

		[Fact]
		public void Save_WithCpixContainingContentKeyPeriodsWithNonUniqueIds_FailsSchemaValidation()
		{
			var document = new CpixDocument();
			document.ContentKeyPeriods.Add(new ContentKeyPeriod { Id = "duplicate", Index = 1 });
			document.ContentKeyPeriods.Add(new ContentKeyPeriod { Id = "duplicate", Index = 2 });

			var ex = Assert.Throws<XmlSchemaValidationException>(() => document.Save(new MemoryStream()));
			Assert.Contains("is already used as an ID", ex.Message);
		}

		[Fact]
		public void Load_WithCpixContainingContentKeyPeriodsWithNonUniqueIds_FailsSchemaValidation()
		{
			var ex = Assert.Throws<XmlSchemaValidationException>(() =>
				CpixDocument.Load(new MemoryStream(Encoding.UTF8.GetBytes("<?xml version=\"1.0\" encoding=\"utf-8\"?><CPIX xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\" xmlns=\"urn:dashif:org:cpix\" xmlns:ds=\"http://www.w3.org/2000/09/xmldsig#\" xmlns:enc=\"http://www.w3.org/2001/04/xmlenc#\" xmlns:pskc=\"urn:ietf:params:xml:ns:keyprov:pskc\"><ContentKeyPeriodList><ContentKeyPeriod id=\"id1\" index=\"1\" /><ContentKeyPeriod id=\"id1\" index=\"2\" /></ContentKeyPeriodList></CPIX>"))));

			Assert.Contains("is already used as an ID", ex.Message);
		}

		[Fact]
		public void Load_WithCpixContainingContentKeyPeriodWithUnspecifiedTimezones_AssumesUtc()
		{
			// By default DateTimeOffsets assume local timezone, if not specified, but
			// we want UTC. Note: this test only makes sense if local timezone is not UTC.
			var document = CpixDocument.Load(new MemoryStream(Encoding.UTF8.GetBytes("<?xml version=\"1.0\" encoding=\"utf-8\"?><CPIX xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\" xmlns=\"urn:dashif:org:cpix\" xmlns:ds=\"http://www.w3.org/2000/09/xmldsig#\" xmlns:enc=\"http://www.w3.org/2001/04/xmlenc#\" xmlns:pskc=\"urn:ietf:params:xml:ns:keyprov:pskc\"><ContentKeyPeriodList><ContentKeyPeriod start=\"2020-09-02T18:40:49\" end=\"2020-09-02T19:40:49\" /></ContentKeyPeriodList></CPIX>"))); ;

			Assert.Single(document.ContentKeyPeriods);
			Assert.Equal(TimeSpan.Zero, document.ContentKeyPeriods.First().Start?.Offset);
			Assert.Equal(TimeSpan.Zero, document.ContentKeyPeriods.First().End?.Offset);
		}

		[Fact]
		public void Roundtrip_WithSignedCollectionOfVariousValidContentKeyPeriods_Succeeds()
		{
			var document = new CpixDocument();

			var expectedPeriod1Index = 1;
			var expectedPeriod2Id = "period_2";
			var expectedPeriod2Index = 2;
			var expectedPeriod3Id = "period_3";
			var expectedPeriod3Start = DateTimeOffset.UtcNow;
			var expectedPeriod3End = DateTimeOffset.UtcNow.AddHours(1);

			document.ContentKeyPeriods.Add(new ContentKeyPeriod { Index = expectedPeriod1Index });
			document.ContentKeyPeriods.Add(new ContentKeyPeriod { Id = expectedPeriod2Id, Index = expectedPeriod2Index});
			document.ContentKeyPeriods.Add(new ContentKeyPeriod { Id = expectedPeriod3Id, Start = expectedPeriod3Start, End = expectedPeriod3End });
			document.ContentKeyPeriods.AddSignature(TestHelpers.Certificate1WithPrivateKey);

			document = TestHelpers.Reload(document);

			Assert.Equal(3, document.ContentKeyPeriods.Count);

			Assert.Null(document.ContentKeyPeriods.ElementAt(0).Id);
			Assert.Equal(expectedPeriod1Index, document.ContentKeyPeriods.ElementAt(0).Index);
			Assert.Null(document.ContentKeyPeriods.ElementAt(0).Start);
			Assert.Null(document.ContentKeyPeriods.ElementAt(0).End);

			Assert.Equal(expectedPeriod2Id, document.ContentKeyPeriods.ElementAt(1).Id);
			Assert.Equal(expectedPeriod2Index, document.ContentKeyPeriods.ElementAt(1).Index);
			Assert.Null(document.ContentKeyPeriods.ElementAt(1).Start);
			Assert.Null(document.ContentKeyPeriods.ElementAt(1).End);

			Assert.Equal(expectedPeriod3Id, document.ContentKeyPeriods.ElementAt(2).Id);
			Assert.Null(document.ContentKeyPeriods.ElementAt(2).Index);
			Assert.Equal(expectedPeriod3Start, document.ContentKeyPeriods.ElementAt(2).Start);
			Assert.Equal(expectedPeriod3End, document.ContentKeyPeriods.ElementAt(2).End);
		}

		[Fact]
		public void Roundtrip_WithCpix24ContentKeyPeriodAttributes_Succeeds()
		{
			var document = new CpixDocument();

			var live = new ContentKeyPeriod { Id = "live", Index = uint.MaxValue, Label = "live-label", Start = SomeTime, Duration = TimeSpan.FromMinutes(5) };
			var vod = new ContentKeyPeriod { Id = "vod", Label = "vod-label", StartOffset = TimeSpan.FromSeconds(30), EndOffset = TimeSpan.FromMinutes(2.5) };
			var vodWithDuration = new ContentKeyPeriod { Id = "vod2", StartOffset = TimeSpan.FromMinutes(2.5), Duration = TimeSpan.FromHours(25) };

			document.ContentKeyPeriods.Add(live);
			document.ContentKeyPeriods.Add(vod);
			document.ContentKeyPeriods.Add(vodWithDuration);
			document.ContentKeyPeriods.AddSignature(TestHelpers.Certificate1WithPrivateKey);

			document = TestHelpers.Reload(document);

			var loadedLive = document.ContentKeyPeriods.Single(p => p.Id == "live");
			Assert.Equal(live.Index, loadedLive.Index);
			Assert.Equal(live.Label, loadedLive.Label);
			Assert.Equal(live.Start, loadedLive.Start);
			Assert.Equal(live.Duration, loadedLive.Duration);
			Assert.Null(loadedLive.End);

			var loadedVod = document.ContentKeyPeriods.Single(p => p.Id == "vod");
			Assert.Equal(vod.Label, loadedVod.Label);
			Assert.Equal(vod.StartOffset, loadedVod.StartOffset);
			Assert.Equal(vod.EndOffset, loadedVod.EndOffset);
			Assert.Null(loadedVod.Duration);

			var loadedVodWithDuration = document.ContentKeyPeriods.Single(p => p.Id == "vod2");
			Assert.Equal(vodWithDuration.StartOffset, loadedVodWithDuration.StartOffset);
			Assert.Equal(vodWithDuration.Duration, loadedVodWithDuration.Duration);
		}
	}
}
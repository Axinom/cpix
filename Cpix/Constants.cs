using System;

namespace Axinom.Cpix
{
	static class Constants
	{
		public const string CpixNamespace = "urn:dashif:org:cpix";
		public const string PskcNamespace = "urn:ietf:params:xml:ns:keyprov:pskc";
		public const string XmlnsNamespace = "http://www.w3.org/2000/xmlns/";

		public const string XmlDigitalSignatureNamespace = "http://www.w3.org/2000/09/xmldsig#";
		public const string XmlEncryptionNamespace = "http://www.w3.org/2001/04/xmlenc#";

		public const string Aes256CbcAlgorithm = "http://www.w3.org/2001/04/xmlenc#aes256-cbc";

		public const string HmacSha512Algorithm = "http://www.w3.org/2001/04/xmldsig-more#hmac-sha512";
		public const string RsaOaepAlgorithm = "http://www.w3.org/2001/04/xmlenc#rsa-oaep-mgf1p";

		public const int MinimumRsaKeySizeInBits = 3072;

		public static readonly string Sha1Oid = "1.3.14.3.2.29";

		public const string Sha512Algorithm = "http://www.w3.org/2001/04/xmlenc#sha512";

		public static readonly int[] ValidContentKeyLengthsInBytes = new[] { 16, 32 };
		public static string ValidContentKeyLengthsHumanReadable => string.Join(", ", ValidContentKeyLengthsInBytes);

		public const int ContentKeyExplicitIvLengthInBytes = 16;

		/// <summary>
		/// AES-256, so 256-bit key.
		/// </summary>
		public const int DocumentKeyLengthInBytes = 256 / 8;

		/// <summary>
		/// HMAC-SHA512, so 512-bit key.
		/// </summary>
		public const int MacKeyLengthInBytes = 512 / 8;

		/// <summary>
		/// The correct order of the entity collection container elements in CPIX XML structure.
		/// The schema specifies an ordered sequence and we need to ensure that we always generate
		/// the elements in the correct XML document order, regardless of their order in time.
		/// 
		/// Inside the top-level elements, things are simple and life is easy. All we care about is the top layer.
		/// 
		/// Values are name-namespace pairs.
		/// </summary>
		public static readonly Tuple<string, string>[] TopLevelXmlElementOrder =
		{
			new Tuple<string, string>(RecipientCollection.ContainerXmlElementName, CpixNamespace),
			new Tuple<string, string>(ContentKeyCollection.ContainerXmlElementName, CpixNamespace),
			new Tuple<string, string>(DrmSystemCollection.ContainerXmlElementName, CpixNamespace),
			new Tuple<string, string>(ContentKeyPeriodCollection.ContainerXmlElementName, CpixNamespace),
			new Tuple<string, string>(UsageRuleCollection.ContainerXmlElementName, CpixNamespace),
			new Tuple<string, string>("UpdateHistoryItemList", CpixNamespace),
			new Tuple<string, string>("Signature", XmlDigitalSignatureNamespace),
		};

		/// <summary>
		/// Valid values for the encryption scheme of new content keys: the Common Encryption
		/// protection scheme names, and the HLS encryption methods that encrypt content (HLS also
		/// defines NONE, which makes no sense for a content key).
		/// </summary>
		public static readonly string[] ValidCommonEncryptionSchemes = { "cenc", "cens", "cbc1", "cbcs", "AES-128", "SAMPLE-AES", "SAMPLE-AES-CTR" };

		/// <summary>
		/// The CPIX version that this library implements and writes into new documents.
		/// </summary>
		public const string CpixVersion = "2.4";

		/// <summary>
		/// The name CPIX 2.3 and older used for the HLS multiVariant playlist. We still accept it
		/// when loading documents, because some producers use it in CPIX 2.4 documents too.
		/// </summary>
		public const string LegacyMasterPlaylistType = "master";

		/// <summary>
		/// Valid values of the HLS HDCP-LEVEL attribute (RFC 8216bis, clause 4.4.6.2).
		/// </summary>
		public static readonly string[] ValidHlsHdcpLevels = { "TYPE-0", "TYPE-1", "NONE" };

		/// <summary>
		/// Canonical XML 1.1 (comments omitted), which CPIX 2.4 requires for signatures.
		/// </summary>
		public const string CanonicalXml11Algorithm = "http://www.w3.org/2006/12/xml-c14n11";
	}
}

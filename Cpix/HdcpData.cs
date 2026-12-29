using System.Linq;

namespace Axinom.Cpix
{
	/// <summary>
	/// HDCP information for a content key, to be inserted into HLS playlists and/or DASH
	/// manifests for the content encrypted with that key.
	/// </summary>
	public sealed class HdcpData
	{
		/// <summary>
		/// Gets or sets the value of the HDCP-LEVEL attribute of the EXT-X-STREAM-INF tag
		/// in an HLS multiVariant playlist: "TYPE-0", "TYPE-1" or "NONE". This is only
		/// meaningful when an HLS playlist is created.
		/// </summary>
		public string HlsHdcpLevel { get; set; }

		/// <summary>
		/// Gets or sets the full well-formed XML fragment for the HDCP OutputProtection
		/// element to be added to a DASH manifest for this content key. This must be a
		/// UTF-8 XML string without a byte order mark. This is only meaningful when a
		/// DASH manifest is created.
		/// </summary>
		public string OutputProtectionData { get; set; }

		internal void ValidateNew()
		{
			if (HlsHdcpLevel == null && OutputProtectionData == null)
				throw new InvalidCpixDataException("HDCP data must have an HLS HDCP level, DASH output protection data, or both.");

			// Only checked for new data, to stay lenient with documents made by others.
			if (HlsHdcpLevel != null && !Constants.ValidHlsHdcpLevels.Contains(HlsHdcpLevel))
			{
				throw new InvalidCpixDataException(
					$"The HLS HDCP level must be one of {string.Join(", ", Constants.ValidHlsHdcpLevels.Select(x => $"'{x}'"))}.");
			}

			ValidateLoaded();
		}

		internal void ValidateLoaded()
		{
			if (OutputProtectionData != null)
				XmlHelpers.ValidateWellFormedXmlFragment(OutputProtectionData, "The HDCP output protection data");
		}
	}
}

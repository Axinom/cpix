using System;

namespace Axinom.Cpix
{
	public sealed class DrmSystem : Entity
	{
		/// <summary>
		/// Gets or sets the system ID of the DRM system that is being signaled.
		/// Refer to the DASH-IF System ID registry for a list of DRM system IDs.
		/// </summary>
		public Guid SystemId { get; set; }

		/// <summary>
		/// Gets or sets the ID of the content key the DRM system signaling entry
		/// references.
		/// </summary>
		public Guid KeyId { get; set; }

		/// <summary>
		/// Gets or sets the full PSSH box, encoded as base64, that shall be added to
		/// ISOBMFF files encrypted with the content key referenced by the DRM system
		/// signaling entry. This data should only be associated with a hierarchical
		/// leaf key.
		/// </summary>
		public string Pssh { get; set; }

		/// <summary>
		/// Gets or sets the content protection data, which is the full well-formed
		/// XML fragment that shall be added under the ContentProtection element in a
		/// DASH manifest. This must be a UTF-8 XML string without a byte order mark.
		/// This data shall not be associated with a hierarchical leaf key.
		/// </summary>
		public string ContentProtectionData { get; set; }

		/// <summary>
		/// Gets or sets the robustness level that is expected from the DRM system for
		/// the representations encrypted with the referenced content key. The value is
		/// DRM-specific and is used as the robustness attribute of the ContentProtection
		/// element in a DASH manifest. In CPIX it is an attribute of the content
		/// protection data, so it can only be set together with
		/// <see cref="ContentProtectionData"/>.
		/// </summary>
		public string Robustness { get; set; }

		/// <summary>
		/// Gets or sets the HLS signaling data to be inserted in HLS multiVariant and/or
		/// media playlists. The data includes #EXT-X-KEY or #EXT-X-SESSION-KEY
		/// tags (depending on the playlist), along with potential proprietary tags.
		/// This data shall not be associated with a hierarchical leaf key.
		/// </summary>
		public HlsSignalingData HlsSignalingData { get; set; }

		/// <summary>
		/// Gets or sets the value that this DRM system adds to the ALLOWED-CPC attribute of
		/// the EXT-X-STREAM-INF tag in an HLS multiVariant playlist, in the format defined by
		/// the HLS specification (for example "com.example.drm:SW/HW"). This is only
		/// meaningful when an HLS playlist is created.
		/// </summary>
		public string HlsAllowedCpc { get; set; }

		/// <summary>
		/// Gets or sets the Smooth Streaming Protection Header data, to be used as
		/// the inner text of the ProtectionHeader XML element in a Smooth Streaming
		/// manifest. This is UTF-8 text without a byte order mark. This data shall
		/// not be associated with a hierarchical leaf key.
		/// </summary>
		public string SmoothStreamingProtectionHeaderData { get; set; }

		internal override void ValidateNewEntity(CpixDocument document)
		{
			ValidateEntity();

			if (Robustness != null && ContentProtectionData == null)
				throw new InvalidCpixDataException("The robustness of a DRM system signaling entry can only be set together with its content protection data.");
		}

		internal override void ValidateLoadedEntity(CpixDocument document)
		{
			ValidateEntity();
		}

		private void ValidateEntity()
		{
			if (SystemId == Guid.Empty)
				throw new InvalidCpixDataException("A system ID must be provided for each DRM system signaling entry.");

			if (KeyId == Guid.Empty)
				throw new InvalidCpixDataException("A content key ID must be provided for each DRM system signaling entry.");

			if (Pssh != null)
			{
				try
				{
					var temp = Convert.FromBase64String(Pssh);
				}
				catch (Exception ex)
				{
					throw new InvalidCpixDataException("The PSSH must be base64-encoded.", ex);
				}
			}

			if (ContentProtectionData != null)
				XmlHelpers.ValidateWellFormedXmlFragment(ContentProtectionData, "The content protection data");
		}
	}
}
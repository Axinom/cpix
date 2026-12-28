using System;
using System.Linq;

namespace Axinom.Cpix
{
	public sealed class ContentKey : Entity
	{
		/// <summary>
		/// Unique ID of the content key.
		/// </summary>
		public Guid Id { get; set; }

		/// <summary>
		/// Gets or sets the value of the content key. Must be 128 bits (16 bytes) long.
		/// Null if the content key was loaded from a CPIX document and could not be decrypted.
		/// </summary>
		public byte[] Value { get; set; }

		/// <summary>
		/// Get or sets the optional IV that is to be explicitly associated with the
		/// content key. The IV must be 128 bits (16 bytes) long. A common use case
		/// involves FairPlay DRM, where the IV is expected to be transported
		/// together with the content key, instead of being extracted from the
		/// content. Otherwise, the use of this IV is not recommended and it should
		/// be ignored even if set.
		/// </summary>
		public byte[] ExplicitIv { get; set; }

		/// <summary>
		/// Gets or sets the encryption scheme that the content key is intended to be
		/// used with. When set on a new content key, the value shall be a Common
		/// Encryption protection scheme name ("cenc", "cens", "cbc1", "cbcs") or an HLS
		/// encryption method ("AES-128", "SAMPLE-AES", "SAMPLE-AES-CTR"). If omitted,
		/// then content may be encrypted using any encryption scheme. Loaded content
		/// keys may have other values.
		/// </summary>
		public string CommonEncryptionScheme { get; set; }

		/// <summary>
		/// Gets or sets the identifier of the asset or content that this key protects.
		/// This allows one document to carry the keys of several assets. It cannot be
		/// used together with the document-level <see cref="CpixDocument.ContentId"/>.
		/// </summary>
		public string ContentId { get; set; }

		/// <summary>
		/// Gets or sets the HDCP information for this content key, to be inserted into
		/// HLS playlists and/or DASH manifests.
		/// </summary>
		public HdcpData HdcpData { get; set; }

		/// <summary>
		/// Gets whether the content key is a loaded encrypted content key.
		/// </summary>
		internal bool IsLoadedEncryptedKey { get; set; }

		internal override void ValidateLoadedEntity(CpixDocument document)
		{
			ValidateEntity(document);

			HdcpData?.ValidateLoaded();

			// We skip length check if we do not have a value for an encrypted key (it will be read-only).
			if (IsLoadedEncryptedKey && Value != null)
				ValidateContentKeyValueAndSize(document);
		}

		internal override void ValidateNewEntity(CpixDocument document)
		{
			ValidateEntity(document);

			// Only checked for new keys, to stay lenient with documents made by others.
			if (CommonEncryptionScheme != null && !Constants.ValidCommonEncryptionSchemes.Contains(CommonEncryptionScheme))
			{
				throw new InvalidCpixDataException(
					$"The encryption scheme associated with content keys must be one of " +
					$"{string.Join(", ", Constants.ValidCommonEncryptionSchemes.Select(x => $"'{x}'"))}.");
			}

			HdcpData?.ValidateNew();

			ValidateContentKeyValueAndSize(document);
		}

		private void ValidateEntity(CpixDocument document)
		{
			if (Id == Guid.Empty)
				throw new InvalidCpixDataException("A unique key ID must be provided for each content key.");

			if (ExplicitIv != null && ExplicitIv.Length != Constants.ContentKeyExplicitIvLengthInBytes)
				throw new InvalidCpixDataException($"The explicit IVs associated with content keys must be {Constants.ContentKeyExplicitIvLengthInBytes} byte long.");
		}

		private void ValidateContentKeyValueAndSize(CpixDocument document)
		{
			// We support content keys without a value because many packagers
			// create such documents for requesting keys from key services,
			// which then fill in the value.
			if (Value != null && !Constants.ValidContentKeyLengthsInBytes.Contains(Value.Length))
				throw new InvalidCpixDataException($"A content key must have a key value with a byte-size from the set: {Constants.ValidContentKeyLengthsHumanReadable}.");
		}
	}
}

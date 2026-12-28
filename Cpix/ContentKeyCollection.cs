using Axinom.Cpix.Internal;
using System;
using System.Linq;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Axinom.Cpix
{
	sealed class ContentKeyCollection : EntityCollection<ContentKey>
	{
		public const string ContainerXmlElementName = "ContentKeyList";

		public ContentKeyCollection(CpixDocument document) : base(document)
		{
		}

		internal override string ContainerName => ContainerXmlElementName;

		protected override XmlElement SerializeEntity(XmlDocument document, XmlNamespaceManager namespaces, XmlElement container, ContentKey entity)
		{
			var element = new ContentKeyElement
			{
				KeyId = entity.Id,
				ExplicitIv = entity.ExplicitIv,
				CommonEncryptionScheme = entity.CommonEncryptionScheme,
				ContentId = entity.ContentId,
			};

			if (entity.HdcpData != null)
			{
				element.HdcpData = new HdcpDataElement
				{
					HlsHdcpLevel = entity.HdcpData.HlsHdcpLevel
				};

				if (entity.HdcpData.OutputProtectionData != null)
					element.HdcpData.OutputProtectionData = Convert.ToBase64String(Encoding.UTF8.GetBytes(entity.HdcpData.OutputProtectionData));
			}

			// We support content keys without a value because many packagers
			// create such documents for requesting keys from key services,
			// which then fill in the value.
			if (entity.Value != null)
			{
				element.Data = new DataElement
				{
					Secret = new SecretDataElement()
				};

				if (Document.Recipients.Any())
				{
					// We have to encrypt the key. Okay. Ensure we have the crypto values available.
					if (Document.DocumentKey == null)
						Document.GenerateKeys();

					// Unique IV is generated for every content key.
					var iv = new byte[128 / 8];

					using (var random = RandomNumberGenerator.Create())
						random.GetBytes(iv);

					var aes = new AesManaged
					{
						BlockSize = 128,
						KeySize = 256,
						Key = Document.DocumentKey,
						Mode = CipherMode.CBC,
						Padding = PaddingMode.PKCS7,
						IV = iv
					};

					var mac = new HMACSHA512(Document.MacKey);

					using (var encryptor = aes.CreateEncryptor())
					{
						var encryptedValue = encryptor.TransformFinalBlock(entity.Value, 0, entity.Value.Length);

						// NB! We prepend the IV to the value when saving an encrypted value to the document field.
						var fieldValue = iv.Concat(encryptedValue).ToArray();

						element.Data.Secret.EncryptedValue = new EncryptedXmlValue
						{
							CipherData = new CipherDataContainer
							{
								CipherValue = fieldValue
							},
							EncryptionMethod = new EncryptionMethodDeclaration
							{
								Algorithm = Constants.Aes256CbcAlgorithm
							}
						};

						// Never not MAC.
						element.Data.Secret.ValueMAC = mac.ComputeHash(fieldValue);
					}
				}
				else
				{
					// We are saving the key in the clear.
					element.Data.Secret.PlainValue = entity.Value;
				}
			}

			return XmlHelpers.AppendChildAndReuseNamespaces(element, container);
		}

		protected override ContentKey DeserializeEntity(XmlElement element, XmlNamespaceManager namespaces)
		{
			var contentKey = XmlHelpers.Deserialize<ContentKeyElement>(element);
			contentKey.LoadTimeValidate();

			if (contentKey.HasPlainValue && Document.Recipients.Any())
				throw new InvalidCpixDataException("A content key was delivered in the clear but delivery data was defined. Malformed CPIX!?");

			byte[] value = null;

			// With CPIX 2.4, content keys may be encrypted with different document keys.
			if (contentKey.HasEncryptedValue && Document.TryGetLoadedDocumentKey(contentKey.KeyId, out var documentKey, out var macKey))
			{
				var mac = new HMACSHA512(macKey);

				var calculatedMac = mac.ComputeHash(contentKey.Data.Secret.EncryptedValue.CipherData.CipherValue);

				if (!calculatedMac.SequenceEqual(contentKey.Data.Secret.ValueMAC))
					throw new SecurityException("MAC validation failed - a content key value has been tampered with!");

				var iv = contentKey.Data.Secret.EncryptedValue.CipherData.CipherValue.Take(128 / 8).ToArray();
				var encryptedKey = contentKey.Data.Secret.EncryptedValue.CipherData.CipherValue.Skip(128 / 8).ToArray();

				var aes = new AesManaged
				{
					BlockSize = 128,
					KeySize = 256,
					Key = documentKey,
					Mode = CipherMode.CBC,
					Padding = PaddingMode.PKCS7,
					IV = iv
				};

				using (var decryptor = aes.CreateDecryptor())
				{
					value = decryptor.TransformFinalBlock(encryptedKey, 0, encryptedKey.Length);
				}
			}
			else if (contentKey.HasPlainValue)
			{
				value = contentKey.Data.Secret.PlainValue;
			}
			else
			{
				// Value is encrypted and we cannot read it. Nothing to do here.
			}

			HdcpData hdcpData = null;

			if (contentKey.HdcpData != null)
			{
				hdcpData = new HdcpData
				{
					HlsHdcpLevel = contentKey.HdcpData.HlsHdcpLevel
				};

				if (contentKey.HdcpData.OutputProtectionData != null)
					hdcpData.OutputProtectionData = Encoding.UTF8.GetString(Convert.FromBase64String(contentKey.HdcpData.OutputProtectionData));
			}

			return new ContentKey
			{
				Id = contentKey.KeyId,
				ExplicitIv = contentKey.ExplicitIv,
				CommonEncryptionScheme = contentKey.CommonEncryptionScheme,
				ContentId = contentKey.ContentId,
				HdcpData = hdcpData,
				Value = value,
				IsLoadedEncryptedKey = contentKey.HasEncryptedValue
			};
		}

		protected override void ValidateCollectionStateBeforeAdd(ContentKey entity)
		{
			if (this.Any(key => key.Id == entity.Id))
				throw new InvalidOperationException("The collection already contains a content key with the same ID.");

			if (Document.UsesMultipleDocumentKeys)
				throw new InvalidOperationException("New content keys cannot be added to a loaded CPIX document that uses several document keys. This library can read such documents but only writes documents with a single document key.");

			if (!Document.ContentKeysAreReadable)
				throw new InvalidOperationException("New content keys cannot be added to a loaded CPIX document that contains encrypted content keys if you do not possess a delivery key.");

			base.ValidateCollectionStateBeforeAdd(entity);
		}
	}
}

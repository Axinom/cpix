using Axinom.Cpix.Internal;
using System;
using System.Linq;
using System.Text;
using System.Xml;

namespace Axinom.Cpix
{
	sealed class DrmSystemCollection : EntityCollection<DrmSystem>
	{
		public const string ContainerXmlElementName = "DRMSystemList";

		public DrmSystemCollection(CpixDocument document) : base(document)
		{
		}

		internal override string ContainerName => ContainerXmlElementName;

		protected override XmlElement SerializeEntity(XmlDocument document, XmlNamespaceManager namespaces, XmlElement container, DrmSystem entity)
		{
			var drmSystemElement = new DrmSystemElement
			{
				SystemId = entity.SystemId,
				KeyId = entity.KeyId,
				HlsAllowedCpc = entity.HlsAllowedCpc,
				Pssh = entity.Pssh,
				SmoothStreamingProtectionHeaderData = entity.SmoothStreamingProtectionHeaderData
			};

			if (entity.ContentProtectionData != null)
			{
				drmSystemElement.ContentProtectionData = new ContentProtectionDataElement
				{
					Robustness = entity.Robustness,
					Value = Convert.ToBase64String(Encoding.UTF8.GetBytes(entity.ContentProtectionData))
				};
			}

			if (entity.HlsSignalingData?.MultiVariantPlaylistData != null)
			{
				drmSystemElement.HlsSignalingData.Add(new HlsSignalingDataElement
				{
					Playlist = HlsPlaylistType.MultiVariant,
					Value = Convert.ToBase64String(Encoding.UTF8.GetBytes(entity.HlsSignalingData.MultiVariantPlaylistData))
				});
			}

			if (entity.HlsSignalingData?.MediaPlaylistData != null)
			{
				drmSystemElement.HlsSignalingData.Add(new HlsSignalingDataElement
				{
					Playlist = HlsPlaylistType.Media,
					Value = Convert.ToBase64String(Encoding.UTF8.GetBytes(entity.HlsSignalingData.MediaPlaylistData))
				});
			}

			return XmlHelpers.AppendChildAndReuseNamespaces(drmSystemElement, container);
		}

		protected override DrmSystem DeserializeEntity(XmlElement element, XmlNamespaceManager namespaces)
		{
			var drmSystemElement = XmlHelpers.Deserialize<DrmSystemElement>(element);

			drmSystemElement.LoadTimeValidate();

			var drmSystem = new DrmSystem
			{
				SystemId = drmSystemElement.SystemId,
				KeyId = drmSystemElement.KeyId,
				HlsAllowedCpc = drmSystemElement.HlsAllowedCpc,
				Pssh = drmSystemElement.Pssh,
				SmoothStreamingProtectionHeaderData = drmSystemElement.SmoothStreamingProtectionHeaderData
			};

			if (drmSystemElement.ContentProtectionData != null)
			{
				drmSystem.Robustness = drmSystemElement.ContentProtectionData.Robustness;

				// The element may be empty if it only carries the robustness attribute.
				if (!string.IsNullOrEmpty(drmSystemElement.ContentProtectionData.Value))
					drmSystem.ContentProtectionData = Encoding.UTF8.GetString(Convert.FromBase64String(drmSystemElement.ContentProtectionData.Value));
			}

			if (drmSystemElement.HlsSignalingData.Count > 0)
			{
				drmSystem.HlsSignalingData = new HlsSignalingData();

				// LoadTimeValidate() has ensured that there is at most one of each.
				var mediaPlaylistDataAsBase64 = drmSystemElement.HlsSignalingData
					.SingleOrDefault(d => d.IsMediaPlaylistData)?.Value;

				var multiVariantPlaylistDataAsBase64 = drmSystemElement.HlsSignalingData
					.SingleOrDefault(d => d.IsMultiVariantPlaylistData)?.Value;

				if (mediaPlaylistDataAsBase64 != null)
					drmSystem.HlsSignalingData.MediaPlaylistData = Encoding.UTF8.GetString(Convert.FromBase64String(mediaPlaylistDataAsBase64));

				if (multiVariantPlaylistDataAsBase64 != null)
					drmSystem.HlsSignalingData.MultiVariantPlaylistData = Encoding.UTF8.GetString(Convert.FromBase64String(multiVariantPlaylistDataAsBase64));
			}

			return drmSystem;
		}

		protected override void ValidateCollectionStateBeforeAdd(DrmSystem entity)
		{
			if (this.Any(i => i.SystemId == entity.SystemId && i.KeyId == entity.KeyId))
				throw new InvalidOperationException(
					"The collection already contains a DRM system signaling entry with the same system ID and content key ID combination.");

			base.ValidateCollectionStateBeforeAdd(entity);
		}

		internal override void ValidateCollectionStateAfterLoad()
		{
			base.ValidateCollectionStateAfterLoad();

			if (this.Select(i => new { i.SystemId, i.KeyId }).Distinct().Count() != LoadedItems.Count())
				throw new InvalidCpixDataException(
					"The collection contains multiple DRM system signaling entries with the same system ID and content key ID combination.");
		}
	}
}
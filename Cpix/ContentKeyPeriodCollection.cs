using System.Xml;
using Axinom.Cpix.Internal;

namespace Axinom.Cpix
{
	sealed class ContentKeyPeriodCollection : EntityCollection<ContentKeyPeriod>
	{
		public const string ContainerXmlElementName = "ContentKeyPeriodList";

		public ContentKeyPeriodCollection(CpixDocument document) : base(document)
		{
		}

		internal override string ContainerName => ContainerXmlElementName;

		protected override XmlElement SerializeEntity(XmlDocument document, XmlNamespaceManager namespaces, XmlElement container, ContentKeyPeriod entity)
		{
			var contentKeyPeriodElement = new ContentKeyPeriodElement
			{
				Id = entity.Id,
				Index = entity.Index,
				Label = entity.Label,
				Start = entity.Start,
				End = entity.End,
				StartOffset = entity.StartOffset,
				EndOffset = entity.EndOffset,
				Duration = entity.Duration
			};

			return XmlHelpers.AppendChildAndReuseNamespaces(contentKeyPeriodElement, container);
		}

		protected override ContentKeyPeriod DeserializeEntity(XmlElement element, XmlNamespaceManager namespaces)
		{
			var contentKeyPeriodElement = XmlHelpers.Deserialize<ContentKeyPeriodElement>(element);

			var contentKeyPeriod = new ContentKeyPeriod
			{
				Id = contentKeyPeriodElement.Id,
				Index = contentKeyPeriodElement.Index,
				Label = contentKeyPeriodElement.Label,
				Start = contentKeyPeriodElement.Start,
				End = contentKeyPeriodElement.End,
				StartOffset = contentKeyPeriodElement.StartOffset,
				EndOffset = contentKeyPeriodElement.EndOffset,
				Duration = contentKeyPeriodElement.Duration
			};

			return contentKeyPeriod;
		}
	}
}
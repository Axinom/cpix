using System.Security.Cryptography.Xml;

namespace Axinom.Cpix.Internal
{
	/// <summary>
	/// Canonical XML 1.1, omitting comments (http://www.w3.org/2006/12/xml-c14n11), which CPIX 2.4
	/// requires for digital signatures. .NET does not implement it, so this reuses the .NET
	/// Canonical XML 1.0 implementation under the Canonical XML 1.1 algorithm identifier.
	/// </summary>
	/// <remarks>
	/// Canonical XML 1.1 differs from 1.0 only in how xml:* attributes are inherited from
	/// ancestor elements that are left out of a document subset: 1.1 does not inherit xml:id
	/// and joins xml:base values instead of copying them. Everything else is identical.
	///
	/// This library signs either the whole document (no ancestors are left out) or a top-level
	/// element, whose only ancestor is the CPIX root element. For a signature on a single element,
	/// .NET canonicalizes a copy of that element without any xml:* attributes of its ancestors.
	/// So the output equals true Canonical XML 1.1 output as long as the CPIX root element has no
	/// xml:* attributes, which CryptographyHelpers.SignXmlElement() requires before signing an element.
	///
	/// This class is public only because CryptoConfig accepts only publicly accessible types.
	/// It is not meant to be used directly.
	/// </remarks>
	public sealed class XmlDsigC14N11Transform : XmlDsigC14NTransform
	{
		public XmlDsigC14N11Transform() : base(includeComments: false)
		{
			Algorithm = Constants.CanonicalXml11Algorithm;
		}
	}
}

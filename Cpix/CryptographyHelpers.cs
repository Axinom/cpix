using Axinom.Cpix.Internal;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Xml;

namespace Axinom.Cpix
{
	static class CryptographyHelpers
	{
		internal static void ValidateRecipientCertificateAndPublicKey(X509Certificate2 certificate)
		{
			if (certificate.SignatureAlgorithm.Value == Constants.Sha1Oid)
				throw new WeakCertificateException("Weak certificates (signed using SHA-1) cannot be used with this library.");

			var rsaKey = certificate.GetRSAPublicKey();

			if (rsaKey == null)
				throw new NotSupportedException("Only RSA keys are currently supported for recipient certificates.");

			if (rsaKey.KeySize < Constants.MinimumRsaKeySizeInBits)
				throw new WeakCertificateException($"The RSA key must be at least {Constants.MinimumRsaKeySizeInBits} bits long.");
		}

		internal static void ValidateSignerCertificate(X509Certificate2 certificate)
		{
			if (certificate.SignatureAlgorithm.Value == Constants.Sha1Oid)
				throw new WeakCertificateException("Weak certificates (signed using SHA-1) cannot be used with this library.");

			if (!certificate.HasPrivateKey)
				throw new ArgumentException("The private key of the supplied signer certificate is not available .");

			var rsaKey = certificate.GetRSAPublicKey();

			if (rsaKey == null)
				throw new NotSupportedException("Only RSA keys are currently supported for signer certificates.");

			if (rsaKey.KeySize < Constants.MinimumRsaKeySizeInBits)
				throw new WeakCertificateException($"The RSA key must be at least {Constants.MinimumRsaKeySizeInBits} bits long.");
		}

		internal static void ValidateRecipientCertificateAndPrivateKey(X509Certificate2 certificate)
		{
			if (certificate.SignatureAlgorithm.Value == Constants.Sha1Oid)
				throw new WeakCertificateException("Weak certificates (signed using SHA-1) cannot be used with this library.");

			if (!certificate.HasPrivateKey)
				throw new ArgumentException("The private key of the supplied recipient certificate is not available .");

			var rsaKey = certificate.GetRSAPublicKey();

			if (rsaKey == null)
				throw new NotSupportedException("Only RSA keys are currently supported for recipient certificates.");

			if (rsaKey.KeySize < Constants.MinimumRsaKeySizeInBits)
				throw new WeakCertificateException($"The RSA key must be at least {Constants.MinimumRsaKeySizeInBits} bits long.");
		}

		private const string XmlNamespace = "http://www.w3.org/XML/1998/namespace";

		static CryptographyHelpers()
		{
			// .NET finds transforms and canonicalization methods by their algorithm identifier
			// through CryptoConfig. It does not know Canonical XML 1.1, so we register our own.
			CryptoConfig.AddAlgorithm(typeof(XmlDsigC14N11Transform), Constants.CanonicalXml11Algorithm);

			// In .NET (Core), SafeCanonicalizationMethods of every SignedXml instance wraps one
			// process-wide list, so adding to it per instance would grow that list on every call
			// and race with other threads that enumerate it during signature checks. We add our
			// algorithm once here instead; static constructors run once and are thread-safe.
			// Implementations that copy the list per instance are handled in CreateSignedXml().
			AuthorizeCanonicalXml11(new SignedXml());
		}

		/// <summary>
		/// Creates a SignedXml instance for creating or verifying CPIX signatures, which accepts
		/// Canonical XML 1.1 (CPIX 2.4) besides the algorithms that .NET considers safe by default.
		/// </summary>
		internal static SignedXml CreateSignedXml(XmlDocument document)
		{
			var signedXml = new SignedXml(document);
			AuthorizeCanonicalXml11(signedXml);

			return signedXml;
		}

		private static void AuthorizeCanonicalXml11(SignedXml signedXml)
		{
			// .NET also uses this list to decide which transforms are allowed in references.
			if (!signedXml.SafeCanonicalizationMethods.Contains(Constants.CanonicalXml11Algorithm))
				signedXml.SafeCanonicalizationMethods.Add(Constants.CanonicalXml11Algorithm);
		}

		/// <summary>
		/// Signs an XML element referenced by ID and places the signature element under the document root element.
		/// Pass an empty string as the element to sign the entire document.
		/// </summary>
		internal static XmlElement SignXmlElement(XmlDocument document, string elementToSignId, X509Certificate2 signer)
		{
			if (document == null)
				throw new ArgumentNullException(nameof(document));

			if (elementToSignId == null)
				throw new ArgumentNullException(nameof(elementToSignId));

			if (signer == null)
				throw new ArgumentNullException(nameof(signer));

			if (elementToSignId != "" && document.DocumentElement.Attributes.Cast<XmlAttribute>().Any(a => a.NamespaceURI == XmlNamespace))
			{
				// See XmlDsigC14N11Transform for why we cannot produce correct Canonical XML 1.1 in this case.
				throw new NotSupportedException("Parts of a CPIX document cannot be signed if the CPIX element has xml:* attributes (such as xml:lang or xml:base).");
			}

			using (var signingKey = signer.GetRSAPrivateKey())
			{
				var signedXml = CreateSignedXml(document);
				signedXml.SigningKey = signingKey;

				// Add each content key assignment rule element as a reference to sign.
				var whatToSign = new Reference
				{
					// A nice strong algorithm without known weaknesses that are easily exploitable.
					DigestMethod = Constants.Sha512Algorithm
				};

				if (elementToSignId == "")
				{
					// Sign the document.
					whatToSign.Uri = "";

					// This is needed because the signature is within the signed data.
					whatToSign.AddTransform(new XmlDsigEnvelopedSignatureTransform());
				}
				else
				{
					// Sign one specific element.
					whatToSign.Uri = "#" + elementToSignId;
				}

				// Without an explicit transform, the signed data would be canonicalized with
				// Canonical XML 1.0. CPIX 2.4 requires Canonical XML 1.1.
				whatToSign.AddTransform(new XmlDsigC14N11Transform());

				signedXml.AddReference(whatToSign);

				// A nice strong algorithm without known weaknesses that are easily exploitable.
				// The below URI is also contained in "SignedXml.XmlDsigRSASHA512Url", but it doesn't
				// have public visibility in the .NET Core version of the library.
				signedXml.SignedInfo.SignatureMethod = "http://www.w3.org/2001/04/xmldsig-more#rsa-sha512";

				// Canonical XML 1.1 (omit comments), as required by CPIX 2.4.
				signedXml.SignedInfo.CanonicalizationMethod = Constants.CanonicalXml11Algorithm;

				// Signer certificate must be delivered with the signature.
				signedXml.KeyInfo.AddClause(new KeyInfoX509Data(signer));

				// Ready to sign! Let's go!
				signedXml.ComputeSignature();

				// Now stick the Signature element it generated back into the document and we are done.
				var signature = signedXml.GetXml();
				return (XmlElement)document.DocumentElement.AppendChild(document.ImportNode(signature, true));
			}
		}
	}
}

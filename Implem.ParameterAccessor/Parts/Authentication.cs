using System.Collections.Generic;
namespace Implem.ParameterAccessor.Parts
{
    public class Authentication
    {
        public string Provider;
        public string DsProvider;
        public string ServiceId;
        public string ExtensionUrl;
        public string ExtensionSecondaryAuthenticationUrl;
        public bool RejectUnregisteredUser;
        public Passkey PasskeyParameters;
        public List<Ldap> LdapParameters;
        public Saml SamlParameters;
        public TrustedProxy TrustedProxyParameters;
    }
}
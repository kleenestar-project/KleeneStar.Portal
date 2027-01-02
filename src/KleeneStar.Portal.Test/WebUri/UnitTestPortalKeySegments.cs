using KleeneStar.Portal.WebParameter;
using KleeneStar.Portal.WebUri;

namespace KleeneStar.Portal.Test.WebUri
{
    /// <summary>
    /// Tests that the pages of the portal are reached by every key the portal gives: a key keeps
    /// the letters of the name it comes from, and a path arrives percent-encoded.
    /// </summary>
    public class UnitTestPortalKeySegments
    {
        /// <summary>
        /// The segment of a request type takes the keys of names in every language, encoded or not.
        /// </summary>
        [Theory]
        [InlineData("sd-incident", true)]
        [InlineData("ger-geräteantrag", true)]
        [InlineData("ger-ger%C3%A4teantrag", true)]
        [InlineData("ger-%D0%B7%D0%B0%D1%8F%D0%B2%D0%BA%D0%B0", true)]
        [InlineData("-incident", false)]
        [InlineData("sd--incident", false)]
        [InlineData("sd incident", false)]
        [InlineData("theme.css", false)]
        public void RequestType_TakesTheKeysOfEveryLanguage(string segment, bool expected)
        {
            Assert.Equal(expected, new RequestTypeKeyUriPathSegmentVariable<RequestTypeKeyParameter>().IsMatched(segment));
        }

        /// <summary>
        /// A key is read as it was given, however often it is handed on.
        /// </summary>
        [Fact]
        public void Keys_AreDecoded()
        {
            Assert.Equal("ger-geräteantrag", new RequestTypeKeyParameter("ger-ger%C3%A4teantrag").Value);
            Assert.Equal("ger-geräteantrag", new RequestTypeKeyParameter("ger-geräteantrag").Value);
            Assert.Equal("gerät-bestellen", new TemplateKeyParameter { Value = "ger%C3%A4t-bestellen" }.Value);
            Assert.Equal("büro", new PortalKeyParameter("b%C3%BCro").Value);
            Assert.Null(new PortalKeyParameter().Value);
        }
    }
}

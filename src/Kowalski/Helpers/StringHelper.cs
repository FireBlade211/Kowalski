using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Kowalski.Helpers
{
    public static class StringHelper
    {
        public static string ConvertToString(object obj)
        {
            if (obj is IEnumerable e)
                return string.Join(", ", e.Cast<object>().Select(x => x.ToString()).ToArray());

            return obj.ToString()!;
        }

        public static string RemoveXmlIndentation(string xml)
        {
            var document = XDocument.Parse(xml);

            var settings = new XmlWriterSettings
            {
                Indent = false,
                OmitXmlDeclaration = document.Declaration == null
            };

            using var writer = new StringWriterWithEncoding(Encoding.UTF8);

            using (var xmlWriter = XmlWriter.Create(writer, settings))
            {
                document.Save(xmlWriter);
            }

            return writer.ToString();
        }

        private sealed class StringWriterWithEncoding : StringWriter
        {
            public StringWriterWithEncoding(Encoding encoding)
            {
                Encoding = encoding;
            }

            public override Encoding Encoding { get; }
        }
    }
}

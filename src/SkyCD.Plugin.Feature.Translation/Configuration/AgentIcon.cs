using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using Avalonia.Media.Imaging;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace SkyCD.Plugin.Feature.Translation.Configuration;

/// <summary>
/// Renders a provider-supplied monochrome glyph (for example an ACP agent registry icon)
/// in the theme foreground. Anything unusable falls back to the neutral glyph.
/// </summary>
internal static class AgentIcon
{
    private const int MaxPaths = 32;

    internal static Control? TryCreateFromBytes(byte[]? icon)
    {
        if (icon is null || icon.Length == 0 || icon.Length > 128 * 1024)
            return null;

        try
        {
            using var stream = new MemoryStream(icon, writable: false);
            if (icon.Length >= 4 && icon[0] == 137 && icon.AsSpan(1, 3).SequenceEqual("PNG"u8))
                return new Image { Source = Bitmap.DecodeToWidth(stream, 32), VerticalAlignment = VerticalAlignment.Center };

            using var reader = XmlReader.Create(stream, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                MaxCharactersInDocument = 128 * 1024,
                XmlResolver = null
            });
            var svg = XElement.Load(reader);
            return svg.Name.LocalName == "svg"
                ? TryCreate(svg.Elements().Where(path => path.Name.LocalName == "path" &&
                    path.Attribute("transform") is null).Select(path => (string?)path.Attribute("d"))
                    .OfType<string>().Take(MaxPaths).ToArray())
                : null;
        }
        catch (Exception exception) when (exception is XmlException or IOException or ArgumentException or
            InvalidOperationException or NotSupportedException)
        {
            return null;
        }
    }

    internal static Control? TryCreate(IReadOnlyList<string>? paths)
    {
        if (paths is null || paths.Count == 0)
        {
            return null;
        }

        var image = new Image { VerticalAlignment = VerticalAlignment.Center };
        var foreground = image.GetResourceObservable("ThemeForegroundBrush");
        var drawing = new DrawingGroup();
        var taken = 0;
        foreach (var path in paths)
        {
            if (taken >= MaxPaths || string.IsNullOrWhiteSpace(path))
            {
                continue;
            }

            Geometry geometry;
            try
            {
                geometry = StreamGeometry.Parse(path);
            }
            catch (Exception exception) when (exception is FormatException or ArgumentException
                or InvalidOperationException or InvalidDataException)
            {
                // Unparseable data and a missing render platform both keep the neutral glyph.
                return null;
            }

            var layer = new GeometryDrawing { Geometry = geometry };
            layer.Bind(GeometryDrawing.BrushProperty, foreground);
            drawing.Children.Add(layer);
            taken++;
        }

        if (taken == 0)
        {
            return null;
        }

        image.Source = new DrawingImage { Drawing = drawing };
        return image;
    }
}

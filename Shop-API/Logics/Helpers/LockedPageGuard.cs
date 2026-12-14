using Shop_API.DTOs.PageDTOs;
using System.Text.Json.Nodes;

namespace Shop_API.Logics.Helpers
{
    public static class LockedPageGuard
    {
        private static readonly Dictionary<string, string[]> StructuralProps = new()
        {
            ["container"] = ["direction", "wrap", "justifyContent", "alignItems", "alignContent", "gap", "rowGap", "columnGap", "maxWidth", "minHeight"],
            ["columns"] = ["gap", "maxWidth", "stackOn", "verticalAlign"],
            ["hero"] = ["align"],
            ["imageText"] = ["imageSide"],
            ["cta"] = ["background"],
            ["contactForm"] = ["showPhone", "showSubject"],
            ["features"] = ["columns"],
            ["gallery"] = ["columns"],
            ["divider"] = ["style"],
            ["spacer"] = ["size"]
        };

        public static PageCapabilitiesDto Capabilities(bool isLocked) => new()
        {
            CanEditContent = !isLocked,
            CanEditSeo = true,
            CanAddBlocks = !isLocked,
            CanDeleteBlocks = !isLocked,
            CanMoveBlocks = !isLocked,
            CanEditStyles = !isLocked,
            CanEditLayout = !isLocked,
            CanEditSlug = !isLocked,
            CanDelete = !isLocked
        };

        public static void EnsureStructureUnchanged(string storedJson, string newJson)
        {
            var stored = Skeleton(PageContentProcessor.Normalize(storedJson));

            var incoming = Skeleton(JsonNode.Parse(newJson));

            if (!JsonNode.DeepEquals(stored, incoming))
            {
                throw new Exceptions.ForbiddenException("ساختار، ترتیب، استایل و چیدمان صفحه‌های ثابت قابل تغییر نیست. فقط محتوا (متن، تصویر، لینک) قابل ویرایش است.");
            }
        }

        private static JsonNode? Skeleton(JsonNode? document)
        {
            if (document is not JsonObject root)
            {
                return null;
            }

            var result = new JsonObject
            {
                ["version"] = root["version"]?.DeepClone(),
                ["settings"] = root["settings"]?.DeepClone(),
                ["blocks"] = Blocks(root["blocks"] as JsonArray)
            };

            return result;
        }

        private static JsonArray Blocks(JsonArray? blocks)
        {
            var result = new JsonArray();

            if (blocks == null)
            {
                return result;
            }

            foreach (var item in blocks)
            {
                if (item is not JsonObject block)
                {
                    result.Add(item?.DeepClone());

                    continue;
                }

                var type = block["type"]?.GetValue<string>() ?? string.Empty;

                var copy = new JsonObject
                {
                    ["id"] = block["id"]?.DeepClone(),
                    ["type"] = type,
                    ["style"] = block["style"]?.DeepClone(),
                    ["responsive"] = block["responsive"]?.DeepClone()
                };

                var props = new JsonObject();

                if (block["props"] is JsonObject source)
                {
                    if (StructuralProps.TryGetValue(type, out var keys))
                    {
                        foreach (var key in keys)
                        {
                            props[key] = source[key]?.DeepClone();
                        }
                    }

                    if (type == "container")
                    {
                        props["blocks"] = Blocks(source["blocks"] as JsonArray);
                    }
                    else if (type == "columns")
                    {
                        var columns = new JsonArray();

                        foreach (var column in (source["columns"] as JsonArray) ?? new JsonArray())
                        {
                            if (column is JsonObject c)
                            {
                                columns.Add(new JsonObject
                                {
                                    ["span"] = c["span"]?.DeepClone(),
                                    ["tabletSpan"] = c["tabletSpan"]?.DeepClone(),
                                    ["mobileSpan"] = c["mobileSpan"]?.DeepClone(),
                                    ["style"] = c["style"]?.DeepClone(),
                                    ["blocks"] = Blocks(c["blocks"] as JsonArray)
                                });
                            }
                        }

                        props["columns"] = columns;
                    }
                }

                copy["props"] = props;

                result.Add(copy);
            }

            return result;
        }
    }
}

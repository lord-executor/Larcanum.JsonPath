using System.Text.Json;
using System.Text.Json.Nodes;

namespace Larcanum.JsonPath;

/// <summary>
/// JSONPath query extension methods for <see cref="JsonNode"/>.
/// </summary>
public static class JsonNodeJsonPathExtensions
{
    extension(JsonNode? node)
    {
        /// <summary>
        /// Evaluates <paramref name="path"/> against <paramref name="node"/> and deserializes the single
        /// matching value to <typeparamref name="T"/>.
        /// </summary>
        /// <exception cref="InvalidOperationException">The query matched zero or more than one node.</exception>
        public T? Get<T>(string path)
        {
            var target = node.GetAll(path).Single();
            return target == null ? default : target.GetValue<T>();
        }

        /// <summary>
        /// Evaluates <paramref name="path"/> against <paramref name="node"/> and deserializes the first
        /// matching value to <typeparamref name="T"/>, or returns <c>default</c> if there is no match.
        /// </summary>
        public T? GetFirst<T>(string path)
        {
            foreach (var match in node.GetAll(path))
            {
                return match.Deserialize<T>();
            }

            return default;
        }

        /// <summary>
        /// Evaluates <paramref name="path"/> against <paramref name="node"/> and returns every matching value.
        /// </summary>
        public IEnumerable<JsonNode?> GetAll(string path)
        {
            return JsonPathQuery.Parse(path).Evaluate(node, JsonNodeVisitor.Instance);
        }

        /// <summary>
        /// Evaluates <paramref name="path"/> against <paramref name="node"/> and returns every matching value
        /// together with the <see cref="NormalizedPath"/> identifying where in <paramref name="node"/> it was
        /// found.
        /// </summary>
        public IEnumerable<JsonPathMatch<JsonNode?>> GetAllWithPaths(string path)
        {
            return JsonPathQuery.Parse(path).EvaluateWithPaths(node, JsonNodeVisitor.Instance);
        }
    }
}

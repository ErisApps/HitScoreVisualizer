using System;
using Newtonsoft.Json;
using UnityEngine;

namespace HitScoreVisualizer.Utilities.Json;

public class ColorArrayConverter : JsonConverter<Color>
{
	public override void WriteJson(JsonWriter writer, Color value, JsonSerializer serializer)
	{
		writer.WriteStartArray();
		writer.WriteValue(value.r);
		writer.WriteValue(value.g);
		writer.WriteValue(value.b);
		writer.WriteValue(value.a);
		writer.WriteEndArray();
	}

	public override Color ReadJson(JsonReader reader, Type objectType, Color existingValue, bool hasExistingValue, JsonSerializer serializer)
	{
		if (reader.TokenType != JsonToken.StartArray)
		{
			reader.Skip();
			return default;
		}

		var color = default(Color);
		var count = 0;
		var valid = true;

		while (reader.Read() && reader.TokenType != JsonToken.EndArray)
		{
			// Keep reading until the end of the array, even with extra values, so the rest of the config is read correctly
			if (count == 4 || reader.TokenType == JsonToken.Comment)
			{
				reader.Skip();
				continue;
			}

			switch (reader.Value)
			{
				case double value:
					color[count] = (float) value;
					break;
				case long value:
					color[count] = value;
					break;
				default:
					valid = false;
					reader.Skip();
					break;
			}

			count++;
		}

		if (!valid || count < 4)
		{
			return default;
		}

		return color;
	}
}
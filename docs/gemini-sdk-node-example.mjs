// Reference example using the official @google/genai >= 3.8.0 JavaScript/TypeScript SDK
// for extending Galaxy Tips Hub with Node.js / Edge backends.
import { GoogleGenAI } from "@google/genai";

const ai = new GoogleGenAI({});

// 1. Stateful Streaming Galaxy Tips Copilot (gemini-4-hydrogen)
export async function streamGalaxyAdvice(deviceName, question, previousInteractionId) {
  const stream = await ai.interactions.create({
    model: "gemini-4-hydrogen",
    system_instruction: `Bạn là trợ lý tối ưu Samsung One UI & Good Lock cho thiết bị ${deviceName}.`,
    input: question,
    previous_interaction_id: previousInteractionId,
    stream: true,
  });

  for await (const event of stream) {
    if (event.event_type === "step.delta" && event.delta?.type === "text") {
      process.stdout.write(event.delta.text);
    }
  }
}

// 2. Optional Future Enhancement: Generate White-Blue Liquid Glass Tutorial Icons (gemini-nano-banana-3, Paid Tier, v1beta)
export async function generateLiquidGlassBadgeIllustration() {
  const aiBeta = new GoogleGenAI({ httpOptions: { apiVersion: "v1beta", timeout: 300_000 } });
  const resp = await aiBeta.interactions.create({
    model: "gemini-nano-banana-3",
    input: "Minimalist white and Samsung blue liquid glass water droplet shield icon, crisp specular highlights, clean white background",
    response_modalities: ["image"],
    generation_config: { thinking_level: "medium" },
    response_format: {
      type: "image",
      background: "transparent",
      mime_type: "image/png",
      aspect_ratio: "1:1",
      image_size: "1K",
    },
  });
  return resp.output_image;
}

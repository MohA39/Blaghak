module.exports = {
  Prompt: async (systemPrompt, text) => {
    const response = await fetch(
      `http://${process.env.LLAMA_HOST}:${process.env.LLAMA_PORT}/v1/chat/completions`,
      {
        method: "POST",
        body: JSON.stringify({
          messages: [
            { role: "system", content: systemPrompt },
            { role: "user", content: text },
          ],
        }),
      },
    );
    return (await response.json()).choices[0].message.content;
  },

  PromptJSON: async (
    systemPrompt,
    text,
    schema = null,
    mode = "json_object",
    port = null,
  ) => {
    console.log(port);
    const body = {
      messages: [
        { role: "system", content: systemPrompt },
        { role: "user", content: text },
      ],
      response_format: schema
        ? { type: mode, schema } // you can choose "json_object" or "json_schema"
        : { type: "json_object" },
    };
    if (port == null) {
      port = process.env.LLAMA_PORT;
    }
    const response = await fetch(
      `http://${process.env.LLAMA_HOST}:${port}/v1/chat/completions`,
      {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body),
      },
    );

    const data = await response.json();
    const msg = data.choices[0].message;

    // Some APIs return parsed object directly, some as string content
    if (msg.parsed) return msg.parsed;
    return JSON.parse(msg.content);
  },
};

const db = require("../db/connection");
const prompts = require("../Llama/prompts");
const queries = require("../db/queries");

let CurrentlyProcessing = [];

// Expensive computation
async function generateDerived(report) {
  const schema = {
    properties: {
      title: { type: "string", title: "Short Arabic title" },
      category: {
        type: "string",
        enum: [
          "Financial",
          "Organized",
          "Terrorism",
          "Violent",
          "Corruption",
          "Other",
        ],
      },
      summary: { type: "string", title: "Arabic summary" },
      priority: { type: "number", minimum: 0, maximum: 100 },
    },
    required: ["title", "category", "summary", "priority"],
  };

  const systemPrompt = `
You are an information extractor. 
Return ONLY valid JSON that fits the schema.
- "title": short, in **Arabic**.
- "category": must be one of [Financial, Organized, Terrorism, Violent, Corruption, Other].
- "summary": in **Arabic**.
- "priority": a number between 0 and 100. Use varied numbers. 
`;

  const parsed = await prompts.PromptJSON(systemPrompt, report.content, schema);
  CurrentlyProcessing = CurrentlyProcessing.filter((e) => e !== report.id);
  return {
    title: parsed.title,
    category: parsed.category,
    summary: parsed.summary,
    priority: parseFloat(parsed.priority),
    is_anonymous: !report.govid,
  };
}

async function processReports() {
  console.log("Processing started.");
  try {
    // 1. Find reports with no derived entry
    const { rows: reports } = await db.query(`
      SELECT r.*
      FROM intake.submissions r
      LEFT JOIN report_derived d ON r.id = d.report_id
      WHERE d.report_id IS NULL
      LIMIT 10
    `);

    if (reports.length === 0) {
      console.log("No pending reports.");
      return;
    }

    console.log(`Found ${reports.length} reports without derived.`);

    for (const report of reports) {
      if (CurrentlyProcessing.includes(report.id)) {
        continue;
      }

      CurrentlyProcessing.push(report.id);
      try {
        const derived = await generateDerived(
          await queries.getReportDetails(report.id),
        );
        console.log("DERIVED: ");
        console.log(derived);
        await db.query(
          `INSERT INTO report_derived (report_id, title, category, summary, priority, is_anonymous)
           VALUES ($1, $2, $3, $4, $5, $6)`,
          [
            report.id,
            derived.title,
            derived.category,
            derived.summary,
            derived.priority,
            derived.is_anonymous,
          ],
        );

        console.log(`Derived added for report ${report.id}`);
      } catch (err) {
        if (err.code === "23505") {
          // unique violation (another worker inserted first)
          console.log(`Derived already exists for ${report.id}`);
        } else {
          console.error(`Error processing report ${report.id}:`, err);
        }
      }
    }
  } catch (err) {
    console.error("Worker error:", err);
  }
}

module.exports = {
  StartWorker: () => {
    processReports();
    setInterval(processReports, 1000 * 10);
  },
};

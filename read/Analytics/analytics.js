const prompts = require("../Llama/prompts");

const computeInsights = (analytics, opts = {}) => {
  const {
    reportsPerDay = {},
    channelDistribution = [],
    anonymityStats = { anonymous: 0, nonAnonymous: 0 },
    regionalTrust = {},
    regionalUrgency = {},
    regionalFinancial = {},
    regionalOrganized = {},
    regionalTerrorism = {},
    regionalViolent = {},
    regionalCorruption = {},
    regionalOther = {},
  } = analytics || {};

  const { topN = 3, categoryTopN = 3 } = opts;

  const sum = (arr) => arr.reduce((s, v) => s + (Number(v) || 0), 0);

  // Trend Analysis (reports per day)
  const dates = Object.keys(reportsPerDay).sort();
  const counts = dates.map((d) => Number(reportsPerDay[d] || 0));

  const totalReports = sum(counts);
  const daysCount = counts.length;

  // No data
  if (daysCount === 0) {
    return {
      error: "insufficient_data",
      message: "No reportsPerDay entries available.",
      executiveFacts: {},
      keyFindings: {},
      categoryHotspots: [],
      reportingPatterns: {},
    };
  }

  const avgDaily = totalReports / daysCount;

  // Last week / prev week: use available days, not fixed 7 if not available
  const lastWeekDays = Math.min(7, daysCount);
  const lastWeekSlice = counts.slice(-lastWeekDays);
  const lastWeek = sum(lastWeekSlice) / lastWeekDays;

  const prevWeekAvailable = Math.max(0, daysCount - lastWeekDays);
  const prevWeekDays = Math.min(7, prevWeekAvailable);
  let prevWeek = null;
  if (prevWeekDays > 0) {
    const prevWeekSlice = counts.slice(
      -(lastWeekDays + prevWeekDays),
      -lastWeekDays,
    );
    prevWeek = sum(prevWeekSlice) / prevWeekDays;
  }

  // Trend string safely computed
  let trend;
  let trendPercent = null;
  if (prevWeek === null) {
    trend = "insufficient historical data";
  } else if (prevWeek === 0) {
    if (lastWeek === 0) {
      trend = "no change (both weeks zero)";
    } else {
      trend = "increase (previous week zero — percent undefined)";
    }
  } else {
    trendPercent = (100 * (lastWeek - prevWeek)) / prevWeek;
    trend =
      lastWeek >= prevWeek
        ? `increase of ${trendPercent.toFixed(1)}%`
        : `decrease of ${Math.abs(trendPercent).toFixed(1)}%`;
  }

  // Channel distribution
  let topChannel = null;
  let leastChannel = null;
  if (Array.isArray(channelDistribution) && channelDistribution.length > 0) {
    // ensure counts are numbers
    const normalized = channelDistribution.map((c) => ({
      channel: c.channel,
      count: Number(c.count) || 0,
    }));
    topChannel = normalized.reduce((a, b) => (a.count >= b.count ? a : b));
    leastChannel = normalized.reduce((a, b) => (a.count <= b.count ? a : b));
  }

  // Anonymity ratio
  const anonTotal = Number(anonymityStats.anonymous || 0);
  const nonAnonTotal = Number(anonymityStats.nonAnonymous || 0);
  const anonDenom = anonTotal + nonAnonTotal;
  const globalAnonRatio = anonDenom === 0 ? null : anonTotal / anonDenom;

  // Regional extremes (top & bottom)
  function topAndBottom(dict = {}, n = topN) {
    const entries = Object.entries(dict)
      .map(([k, v]) => ({ region: k, value: Number(v || 0) }))
      .sort((a, b) => b.value - a.value); // descending

    const top = entries.slice(0, Math.min(n, entries.length));
    const bottom = entries.slice(-Math.min(n, entries.length)).reverse(); // ascending (lowest first)

    return { top, bottom };
  }

  const trustExtremes = topAndBottom(regionalTrust, topN);
  const urgencyExtremes = topAndBottom(regionalUrgency, topN);

  // Category hotspots (top-K per category)
  function topRegionsForCategory(dict = {}, k = categoryTopN) {
    const entries = Object.entries(dict)
      .map(([region, count]) => ({ region, count: Number(count || 0) }))
      .sort((a, b) => b.count - a.count);
    return entries.slice(0, Math.min(k, entries.length));
  }

  const categoryHotspots = [
    {
      category: "Financial",
      hotspots: topRegionsForCategory(regionalFinancial, categoryTopN),
    },
    {
      category: "Organized",
      hotspots: topRegionsForCategory(regionalOrganized, categoryTopN),
    },
    {
      category: "Terrorism",
      hotspots: topRegionsForCategory(regionalTerrorism, categoryTopN),
    },
    {
      category: "Violent",
      hotspots: topRegionsForCategory(regionalViolent, categoryTopN),
    },
    {
      category: "Corruption",
      hotspots: topRegionsForCategory(regionalCorruption, categoryTopN),
    },
    {
      category: "Other",
      hotspots: topRegionsForCategory(regionalOther, categoryTopN),
    },
  ];

  return {
    executiveFacts: {
      totalReports: totalReports,
      avgDaily,
      trend,
      trendPercent:
        trendPercent === null ? null : Number(trendPercent.toFixed(2)),
      topChannel: topChannel ? topChannel.channel : null,
      leastChannel: leastChannel ? leastChannel.channel : null,
      globalAnonRatio:
        globalAnonRatio === null ? null : Number(globalAnonRatio.toFixed(3)),
    },

    keyFindings: {
      trust: {
        highest: trustExtremes.top,
        lowest: trustExtremes.bottom,
      },
      urgency: {
        highest: urgencyExtremes.top,
        lowest: urgencyExtremes.bottom,
      },
    },

    categoryHotspots,
    reportingPatterns: {
      lastWeek,
      prevWeek,
      trend,
      trendPercent:
        trendPercent === null ? null : Number(trendPercent.toFixed(2)),
      lastWeekDays,
      prevWeekDays,
    },
  };
};

const generateInsightTexts = async (insights) => {
  const systemPrompt = `
أنت محلل بيانات  يكتب تقارير موجزة باللغة العربية بناءً على حقائق مُعطاة.
المخرجات المطلوبة (بصيغ JSON مُطابقة للمخطط المرفق):
- الملخص التنفيذي (executiveSummary): فقرة واحدة، 2-5 جمل، تذكر الأرقام الأساسية.
- النتائج (keyFindings): مصفوفة نقاط قصيرة (3-6 عناصر)، كل عنصر جملة واحدة.
- الرؤى الأساسية (coreInsights): مصفوفة (2-5 عناصر)، تشرح "لماذا" بشكل موجز.
- التوصيات (recommendations): مصفوفة (2-6 عناصر)، قابلة للتنفيذ ومرقّمة (جمل قصيرة).

قواعد:
- لا تستخدم كلمات مثل "insightsCore" أو "recommendations" داخل النص كمُعرّفات.
- لا تكرر نفس الجملة بصيغتين مختلفتين.
- إذا استخدمت أرقامًا، أشر إلى مصدرها مثل "من البيانات" أو "من المتوسط اليومي".
- طول الملخص: 50-250 كلمة كحد أقصى.
- الأسلوب: رسمي، واضح، موجز، موجه لصانع قرار حكومي.
- إن فشلت في الوفاء بالمخطط، أعد صياغة النتيجة فقط مرة واحدة.

أنت ستُرجع **بِدقة** كائن JSON مطابق للمخطط التالي (لا شيء آخر).
  `;
  console.log(process.env.LLAMA_PORT_12B);
  // feed facts directly, ask the model to structure
  const result = await prompts.PromptJSON(
    systemPrompt,
    JSON.stringify(insights, null, 2), // structured facts as input text
    {
      type: "object",
      properties: {
        executiveSummary: { type: "string" },
        keyFindings: {
          type: "array",
          items: { type: "string" },
        },
        coreInsights: {
          type: "object",
          properties: {
            volume: { type: "string" },
            anonymity: { type: "string" },
            regionalTrust: { type: "string" },
            regionalUrgency: { type: "string" },
            channelDistribution: { type: "string" },
          },
          required: [
            "volume",
            "anonymity",
            "regionalTrust",
            "regionalUrgency",
            "channelDistribution",
          ],
        },
        recommendations: {
          type: "array",
          items: { type: "string" },
        },
      },
      required: [
        "executiveSummary",
        "keyFindings",
        "coreInsights",
        "recommendations",
      ],
    },
    "json_object",
    process.env.LLAMA_PORT_12B,
  );

  return result;
};

module.exports = { computeInsights, generateInsightTexts };

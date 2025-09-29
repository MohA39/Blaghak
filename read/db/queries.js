const db = require("./connection");
const envelope = require("../crypto/envelope.js");
const format = require("pg-format");

async function getUserDetails(userID) {
  const client = await db.getClient();

  try {
    const { rows } = await db.query(
      "SELECT u.name, u.position, d.name as department_name FROM users AS u JOIN departments AS d ON u.department_id = d.id WHERE u.id = $1",
      [userID],
    );

    return rows[0];
  } catch (err) {
    console.error("Register error:", err);
  } finally {
    client.release();
  }
}

// Very inefficient
async function getReports(userID) {
  const { rows } = await db
    .query(
      "SELECT id, region, category, title, priority, status FROM intake.submissions JOIN report_derived ON intake.submissions.id = report_derived.report_id",
    )
    .catch((e) => {
      console.log(e);
    });

  // Filtering is used as a quick permissions implementation
  const accessibleReports = [];
  for (const row of rows) {
    if (await canAccessReport(userID, row.id)) {
      accessibleReports.push(row);
    }
  }

  return accessibleReports;
}

async function register(device_name, public_key) {
  const client = await db.getClient();

  try {
    const pubKeyBuffer = Buffer.from(public_key, "base64");
    const { rows } = await client.query(
      `SELECT uk.id, uk.key_id, uk.user_id
FROM user_keys uk
WHERE uk.public_key = $1
LIMIT 1`,
      [pubKeyBuffer],
    );

    if (rows.length > 0) {
      const existing = rows[0];

      // Update last_used_at and device_name in case it changed
      await client.query(
        `
    UPDATE user_keys
    SET last_used_at = now(), device_name = $2
    WHERE id = $1
    `,
        [existing.id, device_name],
      );

      await client.query("COMMIT");
      return {
        user_id: existing.user_id,
        key_id: existing.key_id,
      };
    }
    await client.query("BEGIN").catch((e) => {
      console.log(e);
    });

    // create a minimal user
    const userResult = await client.query(
      `
      INSERT INTO users (name, position, department_id, region_id)
      VALUES ($1, NULL, NULL, NULL)
      RETURNING id
      `,
      [device_name], // use device_name as "name" for MVP
    );

    const userId = userResult.rows[0].id;

    // insert key
    const keyResult = await client.query(
      `
      INSERT INTO user_keys (user_id, public_key, device_name)
      VALUES ($1, $2, $3)
      RETURNING id, key_id
      `,
      [userId, pubKeyBuffer, device_name],
    );

    const keyId = keyResult.rows[0].key_id;

    // default permissions (FULL PERMISSIONS, MVP ONLY!!)
    await client
      .query(
        `
      INSERT INTO user_permissions (user_id, permission)
      VALUES ($1, 'can_access'), ($1, 'cross_department'), ($1, 'cross_region'), ($1, 'generate_report')
      ON CONFLICT DO NOTHING
      `,
        [userId],
      )
      .catch((e) => {
        console.log(e);
      });

    await client.query("COMMIT").catch((e) => {
      console.log(e);
    });
    return {
      user_id: userId,
      key_id: keyId,
    };
  } catch (err) {
    await client.query("ROLLBACK");
    console.error("Register error:", err);
  } finally {
    client.release();
  }
}
async function getReportDetails(id) {
  const client = await db.getClient();

  try {
    const { rows } = await db.query(
      `
    SELECT
      *
    FROM intake.submissions 
    LEFT JOIN report_derived ON intake.submissions.id = report_derived.report_id
    WHERE id = $1
  `,
      [id],
    );
    console.log("Attempting to get comments...");
    const { rows: commentRows } = await db.query(
      `
    SELECT *
    FROM report_comments
    WHERE report_id = $1
  `,
      [id],
    );
    for (let i = 0; i < commentRows.length; i++) {
      commentRows[i].author = await getUserDetails(commentRows[i].author_id); // Attach author to comment
    }

    const row = rows[0];

    try {
      const dekKey = await envelope.unwrapDek(
        row.eph_pub,
        row.wrapped_dek,
        row.wrap_iv,
        row.kid,
      );
      const plaintext = await envelope.decryptData(
        dekKey,
        row.data_ct,
        row.data_iv,
      );

      // Files decryption
      const files = [];
      for (let i = 0; i < row.files.length; i++) {
        files.push({
          filename: row.files[i].filename,
          type: row.files[i].type,
          size: row.files[i].size,
          content: await envelope.decryptRAWDataToB64(
            dekKey,
            row.files[i].ct,
            row.files[i].iv,
          ),
        });
      }

      return {
        id: row.id,
        created_at: row.created_at,
        channel: row.channel,
        region: row.region,
        status: row.status,
        ...plaintext,
        files: files,
        title: row.title,
        category: row.category,
        summary: row.summary,
        priority: row.priority,
        is_anonymous: row.is_anonymous,
        comments: commentRows,
      };
    } catch (e) {
      console.error(`Decryption failed for report ${row.id}`, e);
    }
  } catch (err) {
    await client.query("ROLLBACK");
    console.error("Register error:", err);
  } finally {
    client.release();
  }
}

async function getAnalytics(timeframeStartDate, timeframeEndDate) {
  const client = await db.getClient();

  // Use a single window expression so it's easy to change in one place
  const WINDOW_CONDITION = format(
    `s.created_at between %L and %L`,
    timeframeStartDate,
    timeframeEndDate,
  );

  try {
    // Reports per day (last 90 days)
    const reportsPerDayRes = await client.query(`
      SELECT date_trunc('day', s.created_at) AS day, COUNT(*) AS count
      FROM intake.submissions s
      WHERE ${WINDOW_CONDITION}
      GROUP BY day
      ORDER BY day ASC;
    `);
    const reportsPerDay = {};
    reportsPerDayRes.rows.forEach((r) => {
      reportsPerDay[r.day.toISOString().split("T")[0]] = Number(r.count);
    });

    // Channel distribution
    const channelRes = await client.query(`
      SELECT s.channel, COUNT(*) AS count
      FROM intake.submissions s
      WHERE ${WINDOW_CONDITION}
      GROUP BY s.channel;
    `);
    const channelDistribution = channelRes.rows.map((r) => ({
      channel: r.channel,
      count: Number(r.count),
    }));

    // Anonymity stats
    const anonymityRes = await client.query(`
      SELECT 
        SUM(CASE WHEN rd.is_anonymous THEN 1 ELSE 0 END) AS anonymous_count,
        SUM(CASE WHEN NOT rd.is_anonymous THEN 1 ELSE 0 END) AS non_anonymous_count
      FROM report_derived rd
      JOIN intake.submissions s ON rd.report_id = s.id
      WHERE ${WINDOW_CONDITION};
    `);
    const anonymityStats = {
      anonymous: Number(anonymityRes.rows[0].anonymous_count || 0),
      nonAnonymous: Number(anonymityRes.rows[0].non_anonymous_count || 0),
    };

    // Regional Trust = anonymity ratio per region
    const regionalTrustRes = await client.query(`
      SELECT s.region,
             SUM(CASE WHEN rd.is_anonymous THEN 1 ELSE 0 END)::float / NULLIF(COUNT(*),0) AS trust_ratio
      FROM intake.submissions s
      JOIN report_derived rd ON rd.report_id = s.id
      WHERE ${WINDOW_CONDITION}
      GROUP BY s.region;
    `);
    const regionalTrust = {};
    regionalTrustRes.rows.forEach((r) => {
      regionalTrust[r.region] =
        r.trust_ratio === null ? null : Number(r.trust_ratio);
    });

    // Regional Urgency = reports per 10,000 people
    const regionalUrgencyRes = await client.query(`
      SELECT s.region,
             CASE
               WHEN p.population IS NULL OR p.population = 0 THEN NULL
               ELSE (COUNT(*)::float / p.population) * 10000.0
             END AS urgency_score_per_10k
      FROM intake.submissions s
      LEFT JOIN regions p ON s.region = p.name
      WHERE ${WINDOW_CONDITION}
      GROUP BY s.region, p.population;
    `);
    const regionalUrgency = {};
    regionalUrgencyRes.rows.forEach((r) => {
      // Keep null for missing population, otherwise a readable per-10k value
      regionalUrgency[r.region] =
        r.urgency_score_per_10k === null
          ? null
          : Number(r.urgency_score_per_10k);
    });

    // Categories by region
    async function getRegionalCategory(category) {
      const res = await client.query(
        `
        SELECT s.region, COUNT(DISTINCT rd.report_id)::float AS count
        FROM report_derived rd
        JOIN intake.submissions s ON rd.report_id = s.id
        WHERE rd.category = $1
          AND ${WINDOW_CONDITION}
        GROUP BY s.region;
      `,
        [category],
      );

      const dict = {};
      res.rows.forEach((r) => {
        dict[r.region] = Number(r.count);
      });
      return dict;
    }

    const regionalFinancial = await getRegionalCategory("Financial");
    const regionalOrganized = await getRegionalCategory("Organized");
    const regionalTerrorism = await getRegionalCategory("Terrorism");
    const regionalViolent = await getRegionalCategory("Violent");
    const regionalCorruption = await getRegionalCategory("Corruption");
    const regionalOther = await getRegionalCategory("Other");

    return {
      reportsPerDay,
      channelDistribution,
      anonymityStats,
      regionalTrust,
      regionalUrgency,
      regionalFinancial,
      regionalOrganized,
      regionalTerrorism,
      regionalViolent,
      regionalCorruption,
      regionalOther,
      startDate: timeframeStartDate,
      endDate: timeframeEndDate,
    };
  } catch (err) {
    console.error("Error during database operation:", err);
    throw err;
  } finally {
    client.release();
  }
}
async function addComment(
  reportID,
  userID,
  comment,
  action,
  new_dept_id = null,
  new_category = null,
  new_priority = null,
  new_status = null,
) {
  const client = await db.getClient();

  try {
    await client.query("BEGIN");

    // Insert the comment
    await client.query(
      `
      INSERT INTO report_comments (
        report_id,
        author_id,
        comment_content,
        action,
        redirected_to_dept,
        new_priority,
        new_status,
        new_category
      )
      VALUES ($1, $2, $3, $4, $5, $6, $7, $8)
      `,
      [
        reportID,
        userID,
        comment,
        action,
        new_dept_id,
        new_priority,
        new_status,
        new_category,
      ],
    );

    // Apply the action to the report itself
    switch (action) {
      case "Department":
        // IMPLEMENT LATER
        /*await client.query(
            `UPDATE intake.submissions SET department_id = $1 WHERE id = $2`,
            [new_dept_id, reportID]
          );*/
        break;

      case "Category":
        await client.query(
          `UPDATE report_derived SET category = $1 WHERE report_id = $2`,
          [new_category, reportID],
        );
        break;

      case "Priority":
        await client.query(
          `UPDATE report_derived SET priority = $1 WHERE report_id = $2`,
          [new_priority, reportID],
        );
        break;

      case "Status":
        await client.query(
          `UPDATE intake.submissions SET status = $1 WHERE id = $2`,
          [new_status, reportID],
        );
        break;
    }

    await client.query("COMMIT");
  } catch (err) {
    await client.query("ROLLBACK");
    console.error("addComment error:", err);
  } finally {
    client.release();
  }
}
async function getDepartments() {
  const client = await db.getClient();

  try {
    const { rows } = await client.query(
      `
        SELECT id, name FROM departments;
      `,
    );

    return rows;
  } catch (err) {
    console.error("Register error:", err);
  } finally {
    client.release();
  }
}
async function getCategories() {
  const client = await db.getClient();

  try {
    const { rows } = await client.query(
      `
        SELECT * FROM categories;
      `,
    );

    return rows;
  } catch (err) {
    console.error("Register error:", err);
  } finally {
    client.release();
  }
}

async function getUserPermissions(userID) {
  const client = await db.getClient();

  try {
    const { rows } = await db.query(
      "SELECT permission FROM user_permissions WHERE user_id = $1",
      [userID],
    );

    return rows.map((r) => r.permission);
  } catch (err) {
    console.error("Database error:", err);
  } finally {
    client.release();
  }
}

async function getRegionName(regionID) {
  const client = await db.getClient();

  try {
    const { rows } = await db.query("SELECT name FROM regions WHERE id = $1", [
      regionID,
    ]);

    return rows[0].name;
  } catch (err) {
    console.error("Database error:", err);
  } finally {
    client.release();
  }
}
async function canAccessReport(userID, reportID) {
  const client = await db.getClient();

  try {
    const userQuery = `
      SELECT id, department_id, region_id
      FROM users
      WHERE id = $1
    `;
    const { rows: userRows } = await client.query(userQuery, [userID]);
    if (userRows.length === 0) return false;
    const user = userRows[0];

    // Fetch user permissions
    const permissions = await getUserPermissions(userID);

    const hasCrossDept = permissions.includes("cross_department");
    const hasCrossRegion = permissions.includes("cross_region");

    // Fetch report info (category → department, region)
    const reportQuery = `
      SELECT 
  s.id, 
  s.region, 
  r.category, 
  d.id AS department_id
FROM intake.submissions s
JOIN report_derived r ON s.id = r.report_id
JOIN departments d ON d.category = r.category
WHERE s.id = $1;
    `;
    const { rows: reportRows } = await client.query(reportQuery, [reportID]);
    if (reportRows.length === 0) return false;
    const report = reportRows[0];

    // Department check
    const deptAllowed =
      hasCrossDept || user.department_id === report.department_id;

    // Region check
    const regionAllowed =
      hasCrossRegion || (await getRegionName(user.region_id)) == report.region;
    // Final decision
    return deptAllowed && regionAllowed;
  } catch (err) {
    console.error("Database error in canAccessReport:", err);
    return false;
  } finally {
    client.release();
  }
}
module.exports = {
  getReports,
  getReportDetails,
  addComment,
  getDepartments,
  getCategories,
  getUserPermissions,
  register,
  getAnalytics,
};

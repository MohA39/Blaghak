const express = require("express");
express.Router();
const db = require("../db/queries");
const analytics = require("../analytics/analytics");
const JobManager = require("../processing/jobs");

const jobs = new JobManager();

module.exports = function (app) {
  app.post("/api/register", async (req, res) => {
    try {
      console.log(req);
      if (!req.body.device_name || !req.body.public_key) {
        return res
          .status(400)
          .json({ error: "Missing device_name or public_key" });
      }

      const registration = await db.register(
        req.body.device_name,
        req.body.public_key,
      );

      res.status(201).json({
        user_id: registration.user_id,
        key_id: registration.key_id,
        message: "Registered successfully",
      });
    } catch (err) {
      console.log(err);
      res.status(500).json({ error: "Database error" });
    }
  });

  app.get("/api/reports", async (req, res) => {
    try {
      const reports = await db.getReports(req.UserID);
      res.json(reports);
    } catch (err) {
      console.error(err);
      res.status(500).json({ error: "Internal server error" });
    }
  });

  app.get("/api/report/:id", async (req, res) => {
    try {
      if (!(await db.canAccessReport(req.UserID, req.params.id))) {
        throw "Insufficient permission";
      }
      const reportDetails = await db.getReportDetails(req.params.id);

      res.json(reportDetails);
    } catch (err) {
      console.error(err);
      res.status(500).json({ error: "Internal server error" });
    }
  });
  app.post("/api/start-analytics", async (req, res) => {
    try {
      if (
        (await db.getUserPermissions(req.UserID)).includes("generate_report")
      ) {
        throw "Insufficient permission";
      }
      const jobId = jobs.createJob(async () => {
        const data = await db.getAnalytics(
          req.body.startDate,
          req.body.endDate,
        );

        console.log("DATA:::: ");
        console.log(data);

        const insights = analytics.computeInsights(data);

        console.log("INSIGHTS:::: ");
        console.log(insights);
        const textInsights = await analytics.generateInsightTexts(insights);
        return { ...data, ...textInsights };
      });
      res.status(202).json({
        message: "Job started",
        jobId,
        statusUrl: `/analytics/${jobId}`,
      });
    } catch (err) {
      console.error(err);
      res.status(500).json({ error: "Internal server error" });
    }
  });

  app.get("/analytics/:id", (req, res) => {
    const job = jobs.getJob(req.params.id);
    if (!job) return res.status(404).json({ error: "Job not found" });

    res.json(job);
  });

  app.get("/api/departments", async (req, res) => {
    try {
      const data = await db.getDepartments();
      res.json(data);
    } catch (err) {
      console.error(err);
      res.status(500).json({ error: "Database error" });
    }
  });

  app.get("/api/categories", async (req, res) => {
    try {
      const data = await db.getCategories();
      res.json(data);
    } catch (err) {
      console.error(err);
      res.status(500).json({ error: "Database error" });
    }
  });
  app.post("/api/comment", async (req, res) => {
    try {
      if (!(await db.canAccessReport(req.UserID, req.body.ReportID))) {
        throw "Insufficient permission";
      }

      await db.addComment(
        req.body.ReportID,
        req.UserID,
        req.body.Comment,
        req.body.Action,
        req.body.New_dept_id,
        req.body.New_category,
        req.body.New_priority,
        req.body.New_status,
      );
    } catch (err) {
      console.error(err);
      res.status(500).json({ error: "Internal server error" });
    }
  });
};

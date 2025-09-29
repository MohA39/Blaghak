// jobs.js
const crypto = require("crypto");

class JobManager {
  constructor() {
    this.jobs = new Map(); // jobId -> { status, result, error, createdAt }
  }

  createJob(fn) {
    const id = crypto.randomUUID();
    this.jobs.set(id, {
      status: "running",
      result: null,
      error: null,
      createdAt: new Date(),
    });

    // Run the job asynchronously
    Promise.resolve(fn())
      .then((result) => {
        this.jobs.set(id, {
          ...this.jobs.get(id),
          status: "done",
          result,
        });
      })
      .catch((err) => {
        this.jobs.set(id, {
          ...this.jobs.get(id),
          status: "failed",
          error: err.message,
        });

        console.log(err);
      });

    return id;
  }

  getJob(id) {
    return this.jobs.get(id) || null;
  }

  listJobs() {
    return Array.from(this.jobs.entries()).map(([id, data]) => ({
      id,
      ...data,
    }));
  }

  cleanup(olderThanMs = 3600 * 1000) {
    const now = Date.now();
    for (const [id, job] of this.jobs.entries()) {
      if (now - job.createdAt.getTime() > olderThanMs) {
        this.jobs.delete(id);
      }
    }
  }
}

module.exports = JobManager;

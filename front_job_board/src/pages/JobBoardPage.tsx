import { useState } from "react";
import JobOffers from "../components/JobOffers";
import type { Job } from "../models/job";

export default function JobBoardPage() {
  const [, setSelectedJob] = useState<Job | null>(null);

  return (
    <>
      <JobOffers onSelect={setSelectedJob} />
      {/* Później: <CvAnalyzer job={selectedJob} /> obok listy */}
    </>
  );
}
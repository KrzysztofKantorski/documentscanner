import { Link, useNavigate } from "react-router";
import JobForm from "../components/JobForm";
import { createJob } from "../services/jobService";
import type { NewJob } from "../models/job";

export default function CreateJobPage() {
  const navigate = useNavigate();

  const handleSubmit = async (data: NewJob) => {
    await createJob(data); // błąd trafia do formularza, który go wyświetli
    navigate("/");
  };

  return (
    <section className="dj" aria-label="Nowa oferta pracy">
      <header className="dj-top">
        <h1 className="dj-logo">
          <Link to="/">DEVJOBS.AI</Link>
        </h1>
      </header>

      <div className="dj-body">
        <h2 className="dj-heading">Nowa oferta pracy</h2>
        <JobForm onSubmit={handleSubmit} onCancel={() => navigate("/")} />
      </div>
    </section>
  );
}
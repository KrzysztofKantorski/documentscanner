import { Route, Routes } from "react-router";
import AppLayout from "./layouts/AppLayout";
import JobBoardPage from "./pages/JobBoardPage";
import CreateJobPage from "./pages/CreateJobPage";
import NotFoundPage from "./pages/NotFoundPage";

export default function App() {
  return (
    <Routes>
      <Route element={<AppLayout />}>
        <Route index element={<JobBoardPage />} />
        <Route path="jobs/new" element={<CreateJobPage />} />
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  );
}
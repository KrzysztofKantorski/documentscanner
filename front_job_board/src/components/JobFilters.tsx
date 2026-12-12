import type { FilterName, JobFilters as FiltersState } from "../models/job";
import type { FilterOptions } from "../utils/jobFilters";
import FilterSelect from "./FilterSelect";

interface JobFiltersProps {
    filters: FiltersState;
    options: FilterOptions;
    onChange: <K extends FilterName>(name: K, value: FiltersState[K]) => void;
}

export default function JobFilters({ filters, options, onChange }: JobFiltersProps) {
    return (
        <div className="dj-filters">
            <span>Filtry:</span>
            <FilterSelect
              label="Tech stack"
              value={filters.stack}
              options={options.stack}
              onChange={(v) => onChange("stack",v)}/>
            <FilterSelect
              label="Remote/Hybrid/OnSite"
              value={filters.mode}
              options={options.mode}
              onChange={(v) => onChange("mode", v)}
            />
            <FilterSelect
              label="Seniority"
              value={filters.seniority}
              options={options.seniority}
              onChange={(v) => onChange("seniority",v)}
            />
        </div>
    );
}
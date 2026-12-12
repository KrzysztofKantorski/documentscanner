import{ ALL } from "../models/job";

interface FilterSelectProps<T extends string> {
  label: string;
  value: T | typeof ALL;
  options: readonly T[];
  onChange: (value: T | typeof ALL) => void;
}

export default function FilterSelect<T extends string>({
    label,
    value,
    options,
    onChange,
}: FilterSelectProps<T>) {
    return (
        <select className="dj-select"
          aria-label={label}
          data-active={value !== ALL}
          value={value}
          onChange={(e) => onChange(e.target.value as T | typeof ALL)}>
            <option value={ALL}>{label}</option>
            {options.map((option) => (
                <option key={option} value={option}>
                    {option}
                </option>
            ))}
          </select>
    );
}
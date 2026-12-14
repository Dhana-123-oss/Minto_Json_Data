type FormFieldProps = {
  name: string;
  label: string;
  type?: string;
  required?: boolean;
  defaultValue?: string;
  placeholder?: string;
  min?: string;
  step?: string;
};

export function FormField({
  name,
  label,
  type = 'text',
  required = false,
  defaultValue,
  placeholder,
  min,
  step,
}: FormFieldProps) {
  return (
    <label className="field">
      {label}
      <input
        name={name}
        type={type}
        defaultValue={defaultValue}
        placeholder={placeholder}
        min={min}
        step={step}
        required={required}
      />
    </label>
  );
}

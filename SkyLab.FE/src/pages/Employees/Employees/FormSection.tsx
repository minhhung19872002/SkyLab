import React from "react";

export interface FormSectionProps {
  number: number;
  title: string;
  subtitle?: React.ReactNode;
  extra?: React.ReactNode;
  children: React.ReactNode;
}

/** Khung 1 phần của form, có số thứ tự */
const FormSection: React.FC<FormSectionProps> = ({ number, title, subtitle, extra, children }) => (
  <section className="employee-form-section">
    <div className="employee-form-section-header">
      <div className="employee-form-section-heading">
        <span className="employee-form-section-number">{number}</span>
        <div>
          <div className="employee-form-section-title">{title}</div>
          {subtitle && <div className="employee-form-section-subtitle">{subtitle}</div>}
        </div>
      </div>
      {extra}
    </div>
    {children}
  </section>
);

export default FormSection;

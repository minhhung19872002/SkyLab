import React from "react";
import { Link } from "react-router-dom";
import type { PageCrumb } from "../../hooks/usePageTitle";

export interface PageHeadingProps {
  heading: string;
  crumbs: PageCrumb[];
  className?: string;
}

/** Breadcrumb (Trang chủ › … › trang hiện tại) + tên trang */
const PageHeading: React.FC<PageHeadingProps> = ({
  heading,
  crumbs,
  className,
}) => (
  <div className={`page-heading${className ? ` ${className}` : ""}`}>
    <nav className="page-heading-crumbs" aria-label="Đường dẫn">
      {crumbs.map((crumb) => (
        <React.Fragment key={crumb.path}>
          <Link to={crumb.path}>{crumb.title}</Link>
          <span className="page-heading-sep" aria-hidden="true">
            ›
          </span>
        </React.Fragment>
      ))}
      <span aria-current="page">{heading}</span>
    </nav>
    <h1 className="page-heading-title">{heading}</h1>
  </div>
);

export default PageHeading;

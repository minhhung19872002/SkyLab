import React from "react";
import EmployeesView from "./Employees/EmployeesView";
import { useEmployeesPage } from "./useEmployeesPage";

/** Container: toàn bộ state/API nằm trong useEmployeesPage */
const EmployeesPage: React.FC = () => <EmployeesView {...useEmployeesPage()} />;

export default EmployeesPage;

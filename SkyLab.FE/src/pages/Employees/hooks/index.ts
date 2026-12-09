import type { useDutyScheduleList as UseDutyScheduleList } from "./useDutyScheduleList";
import type { useEmployeeList as UseEmployeeList } from "./useEmployeeList";

export {
  useEmployeeList,
  ROLE_OPTIONS,
  POSITION_OPTIONS,
  type Department,
  type EmployeeRow,
} from "./useEmployeeList";
export { useEmployeeForm } from "./useEmployeeForm";
export { useEmployeeDetail } from "./useEmployeeDetail";
export { useDutyScheduleList } from "./useDutyScheduleList";

export type EmployeeListState = ReturnType<typeof UseEmployeeList>;
export type DutyScheduleListState = ReturnType<typeof UseDutyScheduleList>;

import React from "react";
import { useCompetencyTab } from "./useCompetencyTab";
import { CompetencyView } from "./CompetencyView";

export interface CompetencyTabProps {
  userId: string;
}

/** Container tab "Năng lực thử nghiệm" (Chi tiết nhân viên) */
const CompetencyTab: React.FC<CompetencyTabProps> = ({ userId }) => {
  const props = useCompetencyTab(userId);
  return <CompetencyView {...props} />;
};

export default CompetencyTab;

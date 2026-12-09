import React from "react";
import BranchesView from "./Branches/BranchesView";
import { useBranchesPage } from "./useBranchesPage";

/** Container: state + API nằm trong useBranchesPage */
const BranchesPage: React.FC = () => {
  const viewProps = useBranchesPage();
  return <BranchesView {...viewProps} />;
};

export default BranchesPage;

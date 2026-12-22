import { Navigate, useLocation } from "react-router-dom";
import { returnPathOf } from "../lib/returnPath";
import { useAuth, type UserRole } from "../auth/useAuth";
import type { ReactNode } from "react";

interface Props {
  role: UserRole;
  children: ReactNode;
}

export function RoleGuard({ role, children }: Props) {
  const { user } = useAuth();
  const location = useLocation();

  if (!user || user.role !== role) {
    return <Navigate to="/forbidden" state={{ from: returnPathOf(location) }} replace />;
  }

  return <>{children}</>;
}

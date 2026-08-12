import { apiClient } from "./client";
import type { Grade, Subject } from "../../types/course";
import type { SubscriptionPlan } from "../../types/payment";

export interface Governorate {
  id: number;
  name: string;
}

export interface Center {
  id: number;
  name: string;
}

export async function fetchGrades() {
  const { data } = await apiClient.get<Grade[]>("/lookups/grades");
  return data;
}

export async function fetchSubjects(gradeId?: number) {
  const { data } = await apiClient.get<Subject[]>("/lookups/subjects", { params: { gradeId } });
  return data;
}

export async function fetchGovernorates() {
  const { data } = await apiClient.get<Governorate[]>("/lookups/governorates");
  return data;
}

export async function fetchCenters(governorateId: number) {
  const { data } = await apiClient.get<Center[]>("/lookups/centers", { params: { governorateId } });
  return data;
}

export async function fetchSubscriptionPlans() {
  const { data } = await apiClient.get<SubscriptionPlan[]>("/lookups/subscription-plans");
  return data;
}

export interface ActiveAd {
  id: number;
  title: string;
  imageUrl: string | null;
  linkUrl: string | null;
}

export async function fetchActiveAds() {
  const { data } = await apiClient.get<ActiveAd[]>("/lookups/ads");
  return data;
}

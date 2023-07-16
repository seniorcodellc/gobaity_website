using System;

namespace YallaBaity.Areas.Api.Services
{
    public static class Extension
    {
        public static string DateToString(this DateTime? dateTime, string format)
        {
            if (dateTime == null)
            {
                return "";
            }
            else
            {
                return dateTime.Value.ToString(format);
            }
        }


        public static double calc_distance(double lat1, double lon1, double lat2, double lon2, char unit)
        {
            if ((lat1 == lat2) && (lon1 == lon2))
            {
                return 0;
            }
            else
            {
                double theta = lon1 - lon2;
                double dist = Math.Sin(deg2rad(lat1)) * Math.Sin(deg2rad(lat2)) + Math.Cos(deg2rad(lat1)) * Math.Cos(deg2rad(lat2)) * Math.Cos(deg2rad(theta));
                dist = Math.Acos(dist);
                dist = rad2deg(dist);
                dist = dist * 60 * 1.1515;
                if (unit == 'K')
                {
                    dist = dist * 1.609344;
                }
                else if (unit == 'N')
                {
                    dist = dist * 0.8684;
                }
                return (dist);
            }
        }

        //:::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::
        //::  This function converts decimal degrees to radians             :::
        //:::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::
        private static double deg2rad(double deg)
        {
            return (deg * Math.PI / 180.0);
        }

        //:::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::
        //::  This function converts radians to decimal degrees             :::
        //:::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::
        private static double rad2deg(double rad)
        {
            return (rad / Math.PI * 180.0);
        }

        public static string get_reminder_date(DateTime date)
        {
            var totalDays = (DateTime.Now - date).TotalDays;
            string dateStr = "";
            if (totalDays > 29 && totalDays < 365)
            {
                dateStr = (int)(totalDays / 30) + " Month";
            }
            else if (totalDays >= 365)
            {
                dateStr = (int)(totalDays / 356) + " Year";
            }
            else
            {
                if ((int)totalDays == 0)
                {
                    dateStr = "Today";
                }
                else if ((int)totalDays == 1)
                {
                    dateStr = "Yesterday";
                }
                else
                {
                    dateStr = (int)totalDays + " Days";
                }
            }
            return dateStr;
        }
    }
}

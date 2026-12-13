package com.infamust.babytime;

import android.app.job.JobParameters;
import android.app.job.JobService;

public final class FeedingNotificationJob extends JobService {
    private volatile JobParameters running;

    @Override public boolean onStartJob(JobParameters params) {
        running = params;
        boolean started = FeedingNotification.refresh(this, () -> running == params, () -> {
            if (running == params) jobFinished(params, false);
        });
        if (!started) running = null;
        return started;
    }

    @Override public boolean onStopJob(JobParameters params) {
        running = null;
        return false;
    }
}
